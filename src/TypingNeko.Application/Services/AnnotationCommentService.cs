using Microsoft.EntityFrameworkCore;
using TypingNeko.Domain.Entities;
using TypingNeko.Domain.Enums;
using TypingNeko.Domain.Services;
using TypingNeko.Infrastructure.Persistence;

namespace TypingNeko.Application.Services;

public sealed class AnnotationCommentService(TypingNekoDbContext db)
{
    public async Task<IReadOnlyDictionary<Guid, IReadOnlyList<string>>> LoadForSessionAsync(
        Guid sessionId,
        Guid learnerId,
        IReadOnlyCollection<Guid> vocabularyEntryIds,
        CancellationToken cancellationToken = default)
    {
        var result = vocabularyEntryIds.ToDictionary(id => id, _ => (IReadOnlyList<string>)Array.Empty<string>());
        if (vocabularyEntryIds.Count == 0) return result;

        var session = await db.PracticeSessions.SingleOrDefaultAsync(
            x => x.Id == sessionId && x.LearnerId == learnerId && x.Status == SessionStatus.Active,
            cancellationToken);
        if (session?.GroupId is not { Length: > 0 } groupId) return result;

        var connection = await db.HypothesisConnections.FindAsync([learnerId], cancellationToken);
        var hypothesisUserId = connection?.HypothesisUserId?.Trim();
        if (string.IsNullOrWhiteSpace(hypothesisUserId)) return result;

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
            .OrderBy(x => x.Uri)
            .ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);

        foreach (var entryId in requestedIds)
        {
            IEnumerable<HypothesisAnnotation> matching;
            if (sourceAnnotationIds.TryGetValue(entryId, out var sourceAnnotationId))
            {
                matching = annotations.Where(x => string.Equals(x.Id, sourceAnnotationId, StringComparison.Ordinal));
            }
            else if (entryTexts.TryGetValue(entryId, out var normalizedText))
            {
                matching = annotations.Where(x =>
                    string.Equals(TypingRules.Normalize(x.HighlightText), normalizedText, StringComparison.Ordinal));
            }
            else
            {
                continue;
            }

            var comments = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var annotation in matching
                .OrderBy(x => CanonicalUri(x.Uri), StringComparer.Ordinal)
                .ThenBy(x => x.Id, StringComparer.Ordinal))
            {
                if (!string.Equals(annotation.AuthorId?.Trim(), hypothesisUserId, StringComparison.Ordinal)) continue;
                if (string.IsNullOrWhiteSpace(annotation.CommentText)) continue;

                var comment = annotation.CommentText.Trim();
                var key = comment.Normalize(System.Text.NormalizationForm.FormC);
                if (!seen.Add(key)) continue;
                comments.Add(comment);
            }

            result[entryId] = comments;
        }

        return result;
    }

    private static string CanonicalUri(string? uri) =>
        string.IsNullOrWhiteSpace(uri) ? string.Empty : uri.Trim();
}
