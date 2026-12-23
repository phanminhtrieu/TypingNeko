namespace TypingNeko.Domain.Entities;

public sealed class DailyPracticeAssignment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid LearnerId { get; set; }
    public string GroupId { get; set; } = HypothesisRoom.LegacyGroupId;
    public DateOnly PracticeDate { get; set; }
    public string TimeZoneId { get; set; } = "UTC";
    public string TagSelectionKey { get; set; } = "legacy";
    public string SelectedTagsJson { get; set; } = "[]";
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public List<DailyPracticeAssignmentWord> Words { get; set; } = [];
    public List<PracticeSession> Sessions { get; set; } = [];
}

public sealed class DailyPracticeAssignmentWord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AssignmentId { get; set; }
    public string SourceAnnotationId { get; set; } = string.Empty;
    public Guid? VocabularyEntryId { get; set; }
    public int Ordinal { get; set; }
    public string DisplayTextSnapshot { get; set; } = string.Empty;
    public DailyPracticeAssignment Assignment { get; set; } = null!;
}