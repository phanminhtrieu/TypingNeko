using System.Net.Sockets;
using System.Text;
using Microsoft.EntityFrameworkCore;
using TypingNeko.Application.Contracts;
using TypingNeko.Domain.Entities;
using TypingNeko.Domain.Enums;
using TypingNeko.Domain.Services;
using TypingNeko.Infrastructure.Hypothesis;
using TypingNeko.Infrastructure.Persistence;

namespace TypingNeko.Application.Services;

public sealed class VocabularyContextService(TypingNekoDbContext db, ISourcePageProvider sourcePageProvider)
{
    private static readonly TimeSpan ResolutionTimeout = TimeSpan.FromSeconds(15);

    public async Task<VocabularyContextResult> ResolveAsync(
        Guid sessionId,
        Guid learnerId,
        Guid vocabularyEntryId,
        CancellationToken cancellationToken = default)
    {
        var session = await db.PracticeSessions.SingleOrDefaultAsync(
            x => x.Id == sessionId && x.LearnerId == learnerId && x.Status == SessionStatus.Active,
            cancellationToken);
        if (session?.GroupId is not { Length: > 0 } groupId)
            throw new InvalidOperationException("Active practice session was not found.");

        string normalizedText;
        string? sourceAnnotationId = null;

        if (session.DailyPracticeAssignmentId is Guid assignmentId)
        {
            var assignmentWord = await db.DailyPracticeAssignmentWords.SingleOrDefaultAsync(
                x => x.Id == vocabularyEntryId && x.AssignmentId == assignmentId,
                cancellationToken);
            if (assignmentWord is null)
                throw new InvalidOperationException("Daily typing target was not found in this practice session.");

            normalizedText = TypingRules.Normalize(assignmentWord.DisplayTextSnapshot);
            sourceAnnotationId = assignmentWord.SourceAnnotationId;

            var hasSuccessfulAttempt = await db.PracticeAttempts.AnyAsync(
                x => x.SessionId == sessionId && x.DailyPracticeAssignmentWordId == assignmentWord.Id && x.Completed,
                cancellationToken);
            if (!hasSuccessfulAttempt)
                throw new InvalidOperationException("Vocabulary context is available only after a correct typing attempt.");
        }
        else
        {
            var entry = await db.VocabularyEntries.SingleOrDefaultAsync(
                x => x.Id == vocabularyEntryId && x.LearnerId == learnerId && x.GroupId == groupId,
                cancellationToken);
            if (entry is null)
                throw new InvalidOperationException("Vocabulary entry was not found in this practice session.");

            normalizedText = entry.NormalizedText;
            var hasSuccessfulAttempt = await db.PracticeAttempts.AnyAsync(
                x => x.SessionId == sessionId && x.VocabularyEntryId == vocabularyEntryId && x.Completed,
                cancellationToken);
            if (!hasSuccessfulAttempt)
                throw new InvalidOperationException("Vocabulary context is available only after a correct typing attempt.");
        }

        var annotations = (await db.HypothesisAnnotations
                .Where(x => x.LearnerId == learnerId && x.GroupId == groupId)
                .ToListAsync(cancellationToken))
            .Where(x => sourceAnnotationId is not null
                ? string.Equals(x.Id, sourceAnnotationId, StringComparison.Ordinal)
                : string.Equals(TypingRules.Normalize(x.HighlightText), normalizedText, StringComparison.Ordinal))
            .OrderBy(x => CanonicalUri(x.Uri), StringComparer.Ordinal)
            .ThenBy(x => x.Id, StringComparer.Ordinal)
            .ToList();

        var now = DateTimeOffset.UtcNow;
        var staleAnnotations = annotations
            .Where(annotation => !AnnotationContextCachePolicy.IsFresh(annotation, now) ||
                (annotation.ContextStatus == HypothesisContextStatus.Available && !HasValidCachedContext(annotation)))
            .ToList();

        if (staleAnnotations.Count > 0)
        {
            var requests = staleAnnotations
                .Where(x => SourceUriPolicy.TryValidate(x.Uri, out _))
                .Select(x => new SourceQuoteRequest(x.Id, new Uri(x.Uri), x.HighlightText, x.SelectorPrefix, x.SelectorSuffix))
                .ToArray();

            IReadOnlyDictionary<string, SourceSentenceResult> results = new Dictionary<string, SourceSentenceResult>();
            if (requests.Length > 0)
            {
                using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                deadline.CancelAfter(ResolutionTimeout);
                try
                {
                    results = await sourcePageProvider.ResolveSentencesAsync(requests, deadline.Token);
                }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                {
                    // A source timeout is an unavailable context, not a practice failure.
                }
                catch (HttpRequestException)
                {
                    // External source failure must not block typing practice.
                }
                catch (IOException)
                {
                    // External source failure must not block typing practice.
                }
                catch (SocketException)
                {
                    // DNS and socket failures must not block typing practice.
                }
            }

            foreach (var annotation in staleAnnotations)
            {
                var result = results.GetValueOrDefault(annotation.Id, SourceSentenceResult.Unavailable);
                if (result.IsAvailable &&
                    result.MatchStart >= 0 && result.MatchLength > 0 &&
                    result.MatchStart + result.MatchLength <= result.Sentence!.Length)
                {
                    annotation.ContextStatus = HypothesisContextStatus.Available;
                    annotation.ContextSentence = result.Sentence;
                    annotation.ContextMatchStart = result.MatchStart;
                    annotation.ContextMatchLength = result.MatchLength;
                }
                else
                {
                    annotation.ContextStatus = HypothesisContextStatus.Unavailable;
                    annotation.ContextSentence = null;
                    annotation.ContextMatchStart = null;
                    annotation.ContextMatchLength = null;
                }
                annotation.ContextFetchedAtUtc = now;
            }

            await db.SaveChangesAsync(cancellationToken);
        }

        var contexts = annotations
            .Where(HasValidCachedContext)
            .Select(CreateCachedContext)
            .Concat(annotations.Select(CreateSelectorExcerpt).Where(context => context is not null).Select(context => context!))
            .GroupBy(context => NormalizeSentence(context.Sentence), StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .ToArray();

        return contexts.Length == 0
            ? new VocabularyContextResult("unavailable", [], "Context is not available for this word.")
            : new VocabularyContextResult("available", contexts);
    }

    public async Task<IReadOnlyList<CachedVocabularyContextDto>> LoadSavedContextsAsync(
        Guid sessionId,
        Guid learnerId,
        IReadOnlyCollection<Guid> vocabularyEntryIds,
        CancellationToken cancellationToken = default)
    {
        if (vocabularyEntryIds.Count == 0) return [];

        var session = await db.PracticeSessions.SingleOrDefaultAsync(
            x => x.Id == sessionId && x.LearnerId == learnerId && x.Status == SessionStatus.Active,
            cancellationToken);
        if (session?.GroupId is not { Length: > 0 } groupId) return [];

        var requestedIds = vocabularyEntryIds.ToHashSet();
        var entryTexts = new Dictionary<Guid, string>();
        var sourceAnnotationIds = new Dictionary<Guid, string>();
        if (session.DailyPracticeAssignmentId is Guid assignmentId)
        {
            var words = await db.DailyPracticeAssignmentWords
                .Where(x => x.AssignmentId == assignmentId && requestedIds.Contains(x.Id))
                .ToListAsync(cancellationToken);
            foreach (var word in words)
                sourceAnnotationIds[word.Id] = word.SourceAnnotationId;
        }
        else
        {
            var entries = await db.VocabularyEntries
                .Where(x => x.LearnerId == learnerId && x.GroupId == groupId && requestedIds.Contains(x.Id))
                .ToListAsync(cancellationToken);
            foreach (var entry in entries)
                entryTexts[entry.Id] = entry.NormalizedText;
        }

        var annotations = await db.HypothesisAnnotations
            .Where(x => x.LearnerId == learnerId && x.GroupId == groupId)
            .ToListAsync(cancellationToken);
        var now = DateTimeOffset.UtcNow;
        var results = new List<CachedVocabularyContextDto>();
        foreach (var entryId in requestedIds)
        {
            IEnumerable<HypothesisAnnotation> matchingAnnotations;
            if (sourceAnnotationIds.TryGetValue(entryId, out var sourceAnnotationId))
            {
                matchingAnnotations = annotations.Where(x => string.Equals(x.Id, sourceAnnotationId, StringComparison.Ordinal));
            }
            else if (entryTexts.TryGetValue(entryId, out var normalizedText))
            {
                matchingAnnotations = annotations.Where(x =>
                    string.Equals(TypingRules.Normalize(x.HighlightText), normalizedText, StringComparison.Ordinal));
            }
            else
            {
                continue;
            }

            var reusableAnnotations = matchingAnnotations
                .Where(x => (HasValidCachedContext(x) && AnnotationContextCachePolicy.IsFresh(x, now)) ||
                    (x.ContextStatus == HypothesisContextStatus.Unavailable && AnnotationContextCachePolicy.IsFresh(x, now)))
                .OrderBy(x => CanonicalUri(x.Uri), StringComparer.Ordinal)
                .ThenBy(x => x.Id, StringComparer.Ordinal)
                .ToList();
            if (reusableAnnotations.Count == 0) continue;

            var contexts = reusableAnnotations
                .Where(HasValidCachedContext)
                .Select(CreateCachedContext)
                .Concat(reusableAnnotations.Select(CreateSelectorExcerpt).Where(x => x is not null).Select(x => x!))
                .GroupBy(context => NormalizeSentence(context.Sentence), StringComparer.OrdinalIgnoreCase)
                .Select(group => group.First())
                .ToArray();
            results.Add(new CachedVocabularyContextDto(
                entryId,
                contexts.Length == 0
                    ? new VocabularyContextResult("unavailable", [], "Context is not available for this word.")
                    : new VocabularyContextResult("available", contexts)));
        }

        return results;
    }

    private static bool HasValidCachedContext(HypothesisAnnotation annotation)
    {
        if (annotation.ContextStatus != HypothesisContextStatus.Available ||
            annotation.ContextSentence is not { } sentence ||
            sentence.Length is <= 0 or > 2000 ||
            annotation.ContextMatchStart is not >= 0 ||
            annotation.ContextMatchLength is not > 0)
        {
            return false;
        }

        var start = annotation.ContextMatchStart.Value;
        var length = annotation.ContextMatchLength.Value;
        return start + length <= sentence.Length;
    }

    private static FallbackContextDto? CreateSelectorExcerpt(HypothesisAnnotation annotation)
    {
        if (annotation.ContextStatus != HypothesisContextStatus.Unavailable)
            return null;

        var prefix = annotation.SelectorPrefix ?? string.Empty;
        var suffix = annotation.SelectorSuffix ?? string.Empty;
        var exact = annotation.HighlightText;
        if (string.IsNullOrWhiteSpace(exact) || prefix.Length + suffix.Length < 12)
            return null;

        var excerpt = string.Concat(prefix, exact, suffix);
        if (excerpt.Length > 2000)
            return null;

        return new FallbackContextDto(
            annotation.Id,
            excerpt,
            prefix.Length,
            exact.Length,
            SourceUriPolicy.TryValidate(annotation.Uri, out var sourceUri) ? sourceUri!.AbsoluteUri : null,
            IsExcerpt: true);
    }

    private static FallbackContextDto CreateCachedContext(HypothesisAnnotation annotation) => new(
        annotation.Id,
        annotation.ContextSentence!,
        annotation.ContextMatchStart!.Value,
        annotation.ContextMatchLength!.Value,
        SourceUriPolicy.TryValidate(annotation.Uri, out var sourceUri) ? sourceUri!.AbsoluteUri : null);

    private static string CanonicalUri(string value)
    {
        if (!SourceUriPolicy.TryValidate(value, out var uri)) return "~" + value;
        var builder = new UriBuilder(uri!) { Fragment = string.Empty };
        return builder.Uri.AbsoluteUri;
    }

    private static string NormalizeSentence(string sentence)
    {
        var normalized = sentence.Normalize(NormalizationForm.FormC);
        var result = new StringBuilder(normalized.Length);
        var pendingSpace = false;
        foreach (var character in normalized.Trim())
        {
            if (char.IsWhiteSpace(character))
            {
                pendingSpace = result.Length > 0;
                continue;
            }
            if (pendingSpace) result.Append(' ');
            result.Append(character);
            pendingSpace = false;
        }
        return result.ToString();
    }
}
