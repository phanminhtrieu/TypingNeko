namespace TypingNeko.Application.Contracts;

public sealed record GoogleWorkspaceDto(Guid Id, string GoogleSubject, string? GoogleEmail, string DisplayName);
public sealed record HypothesisConnectionDto(string Status, string? HypothesisUserId, DateTimeOffset? ConnectedAtUtc);
public sealed record VocabularyTagDto(int Index, string Name);
public sealed record VocabularyDto(Guid Id, string DisplayText, bool IsActive, string? SourceUri, string? SourceAnnotationId, bool IsPhraseConfirmed, string? GroupId = null);
public sealed record FallbackContextDto(string AnnotationId, string Sentence, int MatchStart, int MatchLength, string? SourceUri, bool IsExcerpt = false);
public sealed record VocabularyContextResult(string Status, IReadOnlyList<FallbackContextDto> Contexts, string? Message = null);
public sealed record CachedVocabularyContextDto(Guid VocabularyEntryId, VocabularyContextResult Result);
public sealed record SyncResult(string Status, int ImportedCount, int CreatedCount, int DeduplicatedCount, int RemovedCount, string? Message, string? GroupId = null, string? GroupName = null);
public sealed record HypothesisRoomDto(string GroupId, string Name, string? GroupType, bool IsMember, int VocabularyCount, string SyncStatus, DateTimeOffset? LastSuccessfulSyncUtc, string? SyncMessage);
public sealed record RoomListResult(IReadOnlyList<HypothesisRoomDto> Rooms, bool IsAvailable, bool IsAuthenticated, string? Message);
public sealed record AttemptResult(bool Completed, decimal AccuracyPercent, int[] ErrorPositions, int AttemptNumber, bool CanRetry);
public sealed record SessionResultDto(Guid SessionId, int WordsAttempted, int WordsCompleted, decimal AccuracyPercent, long ElapsedMilliseconds);
public sealed record SessionSummaryDto(Guid Id, DateTimeOffset StartedAtUtc, DateTimeOffset? CompletedAtUtc, int WordsAttempted, int WordsCompleted, decimal AccuracyPercent, long ElapsedMilliseconds, string? GroupId = null);
