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
    public async Task<RoomListResult> GetRoomsAsync(
        Guid learnerId,
        string? token,
        CancellationToken cancellationToken = default,
        IReadOnlyDictionary<string, int>? cachedActiveCounts = null)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return new RoomListResult(await GetRoomDtosAsync(learnerId, cancellationToken, cachedActiveCounts), false, false,
                "Hypothesis is not connected. Saved rooms and vocabulary remain available.");
        }

        try
        {
            var userId = await hypothesis.GetAuthenticatedUserIdAsync(token, cancellationToken);
            var groups = await hypothesis.GetJoinedGroupsAsync(token, cancellationToken);
            var learner = await EnsureLearnerAsync(learnerId, cancellationToken);
            var now = DateTimeOffset.UtcNow;

            var rooms = await db.HypothesisRooms.Where(x => x.LearnerId == learnerId).ToListAsync(cancellationToken);
            foreach (var room in rooms) room.IsMember = false;

            foreach (var group in groups.Where(x => !string.IsNullOrWhiteSpace(x.Id)))
            {
                var room = rooms.FirstOrDefault(x => x.GroupId == group.Id);
                if (room is null)
                {
                    room = new HypothesisRoom { LearnerId = learnerId, GroupId = group.Id };
                    db.HypothesisRooms.Add(room);
                    rooms.Add(room);
                }

                room.Name = string.IsNullOrWhiteSpace(group.Name) ? group.Id : group.Name.Trim();
                room.GroupType = group.Type;
                room.IsMember = true;
                room.LastMembershipCheckUtc = now;
            }

            var connection = await db.HypothesisConnections.FindAsync([learnerId], cancellationToken);
            if (connection is null)
            {
                connection = new HypothesisConnection { LearnerId = learnerId };
                db.HypothesisConnections.Add(connection);
            }
            connection.HypothesisUserId = userId;
            connection.IsEnabled = true;
            learner.DisplayName = string.IsNullOrWhiteSpace(learner.DisplayName) ? "Learner" : learner.DisplayName;

            await db.SaveChangesAsync(cancellationToken);
            return new RoomListResult(await GetRoomDtosAsync(learnerId, cancellationToken, cachedActiveCounts), true, true, null);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (UnauthorizedAccessException)
        {
            return new RoomListResult(await GetRoomDtosAsync(learnerId, cancellationToken, cachedActiveCounts), false, false,
                "Hypothesis did not authenticate the configured account. Check the API token.");
        }
        catch (Exception)
        {
            return new RoomListResult(await GetRoomDtosAsync(learnerId, cancellationToken, cachedActiveCounts), false, false,
                "Hypothesis rooms could not be retrieved. Previously discovered rooms remain available.");
        }
    }

    public async Task<SyncResult> SyncRoomAsync(
        Guid learnerId,
        string? token,
        string groupId,
        CancellationToken cancellationToken = default,
        IReadOnlyCollection<string>? vocabularyTags = null)
    {
        if (string.IsNullOrWhiteSpace(groupId))
            return Failed("A Hypothesis room must be selected before synchronizing.", groupId);
        if (string.IsNullOrWhiteSpace(token))
        {
            await MarkRoomFailedAsync(learnerId, groupId, "Hypothesis API token is not configured.", cancellationToken);
            return Failed("Hypothesis is not connected.", groupId);
        }

        HypothesisGroupResponse selectedGroup;
        IReadOnlyList<HypothesisAnnotationResponse> annotations;
        try
        {
            var userId = await hypothesis.GetAuthenticatedUserIdAsync(token, cancellationToken);
            var groups = await hypothesis.GetJoinedGroupsAsync(token, cancellationToken);
            selectedGroup = groups.FirstOrDefault(x => x.Id.Equals(groupId, StringComparison.Ordinal))
                ?? throw new RoomNotJoinedException("The selected room is no longer joined to this Hypothesis account.");
            await EnsureLearnerAsync(learnerId, cancellationToken);

            var connection = await db.HypothesisConnections.FindAsync([learnerId], cancellationToken);
            if (connection is null)
            {
                connection = new HypothesisConnection { LearnerId = learnerId };
                db.HypothesisConnections.Add(connection);
            }
            connection.HypothesisUserId = userId;
            connection.IsEnabled = true;

            annotations = await hypothesis.SearchAsync(token, groupId, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (RoomNotJoinedException ex)
        {
            var room = await FindRoomAsync(learnerId, groupId, cancellationToken);
            if (room is not null)
            {
                room.IsMember = false;
                room.LastSyncStatus = SyncStatus.Failed;
                room.LastSyncMessage = ex.Message;
                await db.SaveChangesAsync(cancellationToken);
            }
            return Failed(ex.Message, groupId, room?.Name);
        }
        catch (UnauthorizedAccessException)
        {
            await MarkRoomFailedAsync(learnerId, groupId, "Hypothesis did not authenticate the configured account. Check the API token.", cancellationToken);
            return Failed("Hypothesis did not authenticate the configured account. Check the API token.", groupId);
        }
        catch (HttpRequestException)
        {
            await MarkRoomFailedAsync(learnerId, groupId, "Hypothesis could not be reached. The last successful import remains available.", cancellationToken);
            return Failed("Hypothesis could not be reached. The last successful import remains available.", groupId);
        }
        catch (Exception)
        {
            await MarkRoomFailedAsync(learnerId, groupId, "Hypothesis synchronization failed. The last successful import remains available.", cancellationToken);
            return Failed("Hypothesis synchronization failed. The last successful import remains available.", groupId);
        }

        var eligibleTags = vocabularyTags is null
            ? new HashSet<string>(["vocab"], StringComparer.OrdinalIgnoreCase)
            : new HashSet<string>(vocabularyTags.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()), StringComparer.OrdinalIgnoreCase);
        var candidates = annotations
            .Where(x => x.Tags.Any(tag => eligibleTags.Contains(tag.Trim())))
            .GroupBy(x => x.Id, StringComparer.Ordinal)
            .Select(x => x.First())
            .Select(x =>
            {
                var quoteSelector = x.Target
                    .SelectMany(t => t.Selector)
                    .FirstOrDefault(s => !string.IsNullOrWhiteSpace(s.Exact));
                return new
                {
                    x.Id,
                    Uri = x.Uri ?? string.Empty,
                    Highlight = quoteSelector?.Exact ?? x.Text,
                    CommentText = x.Text,
                    AuthorId = x.User,
                    SelectorPrefix = quoteSelector?.Prefix,
                    SelectorSuffix = quoteSelector?.Suffix,
                    x.Updated,
                    x.Created,
                    TagsJson = JsonSerializer.Serialize(x.Tags)
                };
            })
            .Where(x => !string.IsNullOrWhiteSpace(x.Highlight))
            .ToList();

        var roomEntity = await FindRoomAsync(learnerId, groupId, cancellationToken)
            ?? new HypothesisRoom { LearnerId = learnerId, GroupId = groupId };
        if (db.Entry(roomEntity).State == EntityState.Detached) db.HypothesisRooms.Add(roomEntity);
        roomEntity.Name = string.IsNullOrWhiteSpace(selectedGroup.Name) ? groupId : selectedGroup.Name.Trim();
        roomEntity.GroupType = selectedGroup.Type;
        roomEntity.IsMember = true;
        roomEntity.LastMembershipCheckUtc = DateTimeOffset.UtcNow;
        roomEntity.LastSyncMessage = null;

        var candidateNormalizedTexts = new HashSet<string>(StringComparer.Ordinal);
        var knownNormalizedTexts = await db.VocabularyEntries
            .Where(x => x.LearnerId == learnerId && x.GroupId == groupId)
            .Select(x => x.NormalizedText)
            .ToHashSetAsync(cancellationToken);
        var created = 0;
        var deduplicated = 0;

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
                    GroupId = groupId,
                    Uri = candidate.Uri,
                    HighlightText = display,
                    CommentText = string.IsNullOrWhiteSpace(candidate.CommentText) ? null : candidate.CommentText,
                    AuthorId = string.IsNullOrWhiteSpace(candidate.AuthorId) ? null : candidate.AuthorId.Trim(),
                    SelectorPrefix = candidate.SelectorPrefix,
                    SelectorSuffix = candidate.SelectorSuffix,
                    TagsJson = candidate.TagsJson,
                    CreatedAtUtc = candidate.Created,
                    UpdatedAtUtc = candidate.Updated ?? DateTimeOffset.UtcNow
                });
            }
            else
            {
                if (AnnotationContextCachePolicy.SourceChanged(
                        annotation, candidate.Uri, display, candidate.SelectorPrefix, candidate.SelectorSuffix))
                {
                    AnnotationContextCachePolicy.Invalidate(annotation);
                }
                annotation.LearnerId = learnerId;
                annotation.GroupId = groupId;
                annotation.Uri = candidate.Uri;
                annotation.HighlightText = display;
                annotation.CommentText = string.IsNullOrWhiteSpace(candidate.CommentText) ? null : candidate.CommentText;
                annotation.AuthorId = string.IsNullOrWhiteSpace(candidate.AuthorId) ? null : candidate.AuthorId.Trim();
                annotation.SelectorPrefix = candidate.SelectorPrefix;
                annotation.SelectorSuffix = candidate.SelectorSuffix;
                annotation.TagsJson = candidate.TagsJson;
                if (annotation.CreatedAtUtc is null && candidate.Created.HasValue)
                    annotation.CreatedAtUtc = candidate.Created;
                annotation.UpdatedAtUtc = candidate.Updated ?? annotation.UpdatedAtUtc;
                annotation.LastObservedAtUtc = DateTimeOffset.UtcNow;
            }

            if (!knownNormalizedTexts.Add(normalized))
            {
                deduplicated++;
                var existingEntry = await db.VocabularyEntries.FirstOrDefaultAsync(
                    x => x.LearnerId == learnerId && x.GroupId == groupId && x.NormalizedText == normalized,
                    cancellationToken);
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
                GroupId = groupId,
                DisplayText = display,
                NormalizedText = normalized,
                IsActive = true
            });
            created++;
        }

        var staleEntries = await db.VocabularyEntries
            .Where(x => x.LearnerId == learnerId && x.GroupId == groupId && x.IsActive)
            .ToListAsync(cancellationToken);
        var removedCount = 0;
        foreach (var staleEntry in staleEntries)
        {
            if (candidateNormalizedTexts.Contains(staleEntry.NormalizedText)) continue;
            staleEntry.IsActive = false;
            staleEntry.RemovedAtUtc = DateTimeOffset.UtcNow;
            removedCount++;
        }

        roomEntity.LastSyncStatus = candidates.Count == 0 ? SyncStatus.Empty : SyncStatus.Success;
        roomEntity.LastSuccessfulSyncUtc = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        return new SyncResult(
            candidates.Count == 0 ? "empty" : "success",
            candidates.Count,
            created,
            deduplicated,
            removedCount,
            null,
            groupId,
            roomEntity.Name);
    }

    public async Task<IReadOnlyList<HypothesisRoomDto>> GetStoredRoomsAsync(
        Guid learnerId,
        CancellationToken cancellationToken = default,
        IReadOnlyDictionary<string, int>? cachedActiveCounts = null)
        => await GetRoomDtosAsync(learnerId, cancellationToken, cachedActiveCounts);

    private async Task<Learner> EnsureLearnerAsync(Guid learnerId, CancellationToken cancellationToken)
    {
        var learner = await db.Learners.FindAsync([learnerId], cancellationToken);
        if (learner is not null) return learner;
        learner = new Learner { Id = learnerId, DisplayName = "Learner" };
        db.Learners.Add(learner);
        return learner;
    }

    private async Task<HypothesisRoom?> FindRoomAsync(Guid learnerId, string groupId, CancellationToken cancellationToken)
        => await db.HypothesisRooms.FindAsync([learnerId, groupId], cancellationToken);

    private async Task MarkRoomFailedAsync(Guid learnerId, string groupId, string message, CancellationToken cancellationToken)
    {
        var room = await FindRoomAsync(learnerId, groupId, cancellationToken);
        if (room is null) return;
        room.LastSyncStatus = SyncStatus.Failed;
        room.LastSyncMessage = message;
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<IReadOnlyList<HypothesisRoomDto>> GetRoomDtosAsync(Guid learnerId, CancellationToken cancellationToken, IReadOnlyDictionary<string, int>? cachedActiveCounts = null)
    {
        var roomEntities = await db.HypothesisRooms.AsNoTracking()
            .Where(x => x.LearnerId == learnerId && (x.IsMember || x.GroupId == HypothesisRoom.LegacyGroupId))
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

        var result = new List<HypothesisRoomDto>(roomEntities.Count);
        foreach (var room in roomEntities)
        {
            var count = cachedActiveCounts is not null && cachedActiveCounts.TryGetValue(room.GroupId, out var cachedCount)
                ? cachedCount
                : await db.VocabularyEntries.CountAsync(
                    v => v.LearnerId == learnerId && v.GroupId == room.GroupId && v.IsActive,
                    cancellationToken);

            result.Add(new HypothesisRoomDto(
                room.GroupId,
                room.Name,
                room.GroupType,
                room.IsMember,
                count,
                room.LastSyncStatus.ToString().ToLowerInvariant(),
                room.LastSuccessfulSyncUtc,
                room.LastSyncMessage));
        }

        return result;
    }

    private static SyncResult Failed(string message, string? groupId, string? groupName = null)
        => new("failed", 0, 0, 0, 0, message, groupId, groupName);

    private sealed class RoomNotJoinedException(string message) : Exception(message);
}