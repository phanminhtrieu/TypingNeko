namespace TypingNeko.Application.Contracts;

public sealed record DailyPracticeDayDto(
    DateOnly Date,
    bool IsToday,
    bool IsFuture,
    bool HasSection,
    bool IsCompleted,
    int WordCount,
    Guid? AssignmentId);

public sealed record DailyPracticeScheduleDto(
    string GroupId,
    DateOnly WeekStart,
    DateOnly Today,
    DateOnly SelectedDate,
    string TimeZoneId,
    IReadOnlyList<DailyPracticeDayDto> Days,
    string TagSelectionKey = "legacy",
    IReadOnlyList<string>? SelectedTags = null);

public sealed record DailyPracticeSectionDto(
    Guid AssignmentId,
    DateOnly PracticeDate,
    int WordCount,
    bool IsCompleted,
    IReadOnlyList<VocabularyDto> Words,
    string TagSelectionKey = "legacy",
    IReadOnlyList<string>? SelectedTags = null);

public sealed record DailyPracticeDateRange(DateTimeOffset StartUtc, DateTimeOffset EndUtc, string TimeZoneId);

public sealed record DailyPracticeStartDto(
    Guid SessionId,
    Guid AssignmentId,
    string GroupId,
    IReadOnlyList<VocabularyDto> Words,
    bool IsActive = true,
    string TagSelectionKey = "legacy",
    IReadOnlyList<string>? SelectedTags = null);
