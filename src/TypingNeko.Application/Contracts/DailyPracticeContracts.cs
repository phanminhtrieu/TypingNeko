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
    IReadOnlyList<DailyPracticeDayDto> Days);

public sealed record DailyPracticeSectionDto(
    Guid AssignmentId,
    DateOnly PracticeDate,
    int WordCount,
    bool IsCompleted,
    IReadOnlyList<VocabularyDto> Words);

public sealed record DailyPracticeDateRange(DateTimeOffset StartUtc, DateTimeOffset EndUtc, string TimeZoneId);

public sealed record DailyPracticeStartDto(
    Guid SessionId,
    Guid AssignmentId,
    string GroupId,
    IReadOnlyList<VocabularyDto> Words,
    bool IsActive = true);
