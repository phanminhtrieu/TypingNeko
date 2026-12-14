using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TypingNeko.Application.Contracts;
using TypingNeko.Domain.Entities;
using TypingNeko.Domain.Enums;
using TypingNeko.Domain.Services;
using TypingNeko.Infrastructure.Hypothesis;
using TypingNeko.Infrastructure.Persistence;

namespace TypingNeko.Application.Services;

public sealed class HypothesisSyncService(TypingNekoDbContext db, HypothesisApiClient hypothesis)
{
    public async Task<SyncResult> SyncAsync(Guid learnerId, string? token, string? groupId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            await UpdateConnectionAsync(learnerId, SyncStatus.Failed);
            return new SyncResult("failed", 0, 0, 0, 0, "Hypothesis API token is not configured.");
        }

        if (string.IsNullOrWhiteSpace(groupId))
        {
            await UpdateConnectionAsync(learnerId, SyncStatus.Failed);
            return new SyncResult("failed", 0, 0, 0, 0, "A Hypothesis group ID is required. Public and unrelated groups will not be imported.");
        }

        try
        {
            hypothesis.SetApiToken(token);
            var learner = await db.Learners.FindAsync([learnerId], cancellationToken);
            if (learner is null)
            {
                learner = new Learner { Id = learnerId, DisplayName = "Learner" };
                db.Learners.Add(learner);
            }

            IReadOnlyList<HypothesisAnnotationResponse> annotations;
            try
            {
                annotations = await hypothesis.SearchAsync(groupId, cancellationToken);
            }
            catch (HttpRequestException)
            {
                await UpdateConnectionAsync(learnerId, SyncStatus.Failed);
                return new SyncResult("failed", 0, 0, 0, 0, "Hypothesis could not be reached. The last successful import remains available.");
            }

            var candidates = annotations
                .Where(x => x.Tags.Any(t => t.Equals("vocab", StringComparison.OrdinalIgnoreCase)))
                .Select(x => new
                {
                    x.Id,
                    Uri = x.Uri ?? string.Empty,
                    Highlight = x.Target
                        .SelectMany(t => t.Selector)
                        .Select(s => s.Exact)
                        .FirstOrDefault(v => !string.IsNullOrWhiteSpace(v)) ?? x.Text,
                    x.Updated,
                    TagsJson = JsonSerializer.Serialize(x.Tags)
                })
                .Where(x => !string.IsNullOrWhiteSpace(x.Highlight))
                .ToList();

            var created = 0;
            var deduplicated = 0;
            var knownNormalizedTexts = await db.VocabularyEntries
                .AsNoTracking()
                .Where(x => x.LearnerId == learnerId)
                .Select(x => x.NormalizedText)
                .ToHashSetAsync(cancellationToken);
            var candidateNormalizedTexts = new HashSet<string>(StringComparer.Ordinal);

            foreach (var candidate in candidates)
            {
                var display = candidate.Highlight!.Trim();
                var normalized = TypingRules.Normalize(display);
                if (string.IsNullOrWhiteSpace(normalized)) continue;
                candidateNormalizedTexts.Add(normalized);

                var annotation = await db.HypothesisAnnotations.FindAsync([candidate.Id], cancellationToken);
                if (annotation is null)
                {
                    db.HypothesisAnnotations.Add(new HypothesisAnnotation
                    {
                        Id = candidate.Id,
                        LearnerId = learnerId,
                        Uri = candidate.Uri,
                        HighlightText = display,
                        TagsJson = candidate.TagsJson,
                        UpdatedAtUtc = candidate.Updated ?? DateTimeOffset.UtcNow
                    });
                }

                if (!knownNormalizedTexts.Add(normalized))
                {
                    deduplicated++;

                    var existingEntry = await db.VocabularyEntries
                        .FirstOrDefaultAsync(x => x.LearnerId == learnerId && x.NormalizedText == normalized, cancellationToken);
                    if (existingEntry is not null && !existingEntry.IsActive)
                    {
                        existingEntry.IsActive = true;
                        existingEntry.RemovedAtUtc = null;
                    }
                    continue;
                }

                db.VocabularyEntries.Add(new VocabularyEntry
                {
                    LearnerId = learnerId,
                    DisplayText = display,
                    NormalizedText = normalized,
                    IsActive = true
                });
                created++;
            }

            var staleEntries = await db.VocabularyEntries
                .Where(x => x.LearnerId == learnerId && x.IsActive)
                .ToListAsync(cancellationToken);
            var removedCount = 0;
            foreach (var staleEntry in staleEntries)
            {
                if (candidateNormalizedTexts.Contains(staleEntry.NormalizedText)) continue;
                staleEntry.IsActive = false;
                staleEntry.RemovedAtUtc = DateTimeOffset.UtcNow;
                removedCount++;
            }

            await db.SaveChangesAsync(cancellationToken);
            var status = candidates.Count == 0 ? SyncStatus.Empty : SyncStatus.Success;
            await UpdateConnectionAsync(learnerId, status);
            await db.SaveChangesAsync(cancellationToken);

            return new SyncResult(status.ToString().ToLowerInvariant(), candidates.Count, created, deduplicated, removedCount, null);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            await UpdateConnectionAsync(learnerId, SyncStatus.Failed);
            await db.SaveChangesAsync(cancellationToken);
            return new SyncResult("failed", 0, 0, 0, 0, "Hypothesis synchronization failed.");
        }
    }

    private async Task UpdateConnectionAsync(Guid learnerId, SyncStatus status)
    {
        var connection = await db.HypothesisConnections.FindAsync([learnerId]);
        if (connection is null)
        {
            connection = new HypothesisConnection { LearnerId = learnerId };
            db.HypothesisConnections.Add(connection);
        }
        connection.LastSyncStatus = status;
        if (status == SyncStatus.Success || status == SyncStatus.Empty)
            connection.LastSuccessfulSyncUtc = DateTimeOffset.UtcNow;
    }
}
