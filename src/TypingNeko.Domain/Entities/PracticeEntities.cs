using TypingNeko.Domain.Enums;

namespace TypingNeko.Domain.Entities;

public sealed class PracticeSession
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid LearnerId { get; set; }
    public string? GroupId { get; set; }
    public Guid? DailyPracticeAssignmentId { get; set; }
    public DailyPracticeAssignment? DailyPracticeAssignment { get; set; }
    public DateTimeOffset StartedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? CompletedAtUtc { get; set; }
    public SessionStatus Status { get; set; } = SessionStatus.Active;
    public int WordsAttempted { get; set; }
    public int WordsCompleted { get; set; }
    public decimal AccuracyPercent { get; set; }
    public long ElapsedMilliseconds { get; set; }
}

public sealed class PracticeAttempt
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SessionId { get; set; }
    public Guid VocabularyEntryId { get; set; }
    public Guid? DailyPracticeAssignmentWordId { get; set; }
    public string DisplayTextSnapshot { get; set; } = string.Empty;
    public string TypedText { get; set; } = string.Empty;
    public decimal AccuracyPercent { get; set; }
    public int ErrorCount { get; set; }
    public int AttemptNumber { get; set; } = 1;
    public AttemptStatus Status { get; set; } = AttemptStatus.Pending;
    public bool Completed { get; set; }
    public DateTimeOffset StartedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? CompletedAtUtc { get; set; }
}
