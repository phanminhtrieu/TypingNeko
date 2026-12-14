namespace TypingNeko.Application.Contracts;

public sealed record VocabularyDto(Guid Id, string DisplayText, bool IsActive, string? SourceUri, string? SourceAnnotationId, bool IsPhraseConfirmed);
public sealed record SyncResult(string Status, int ImportedCount, int CreatedCount, int DeduplicatedCount, int RemovedCount, string? Message);
public sealed record AttemptResult(bool Completed, decimal AccuracyPercent, int[] ErrorPositions, int AttemptNumber, bool CanRetry);
public sealed record SessionResultDto(Guid SessionId, int WordsAttempted, int WordsCompleted, decimal AccuracyPercent, long ElapsedMilliseconds);
public sealed record SessionSummaryDto(Guid Id, DateTimeOffset StartedAtUtc, DateTimeOffset? CompletedAtUtc, int WordsAttempted, int WordsCompleted, decimal AccuracyPercent, long ElapsedMilliseconds);
