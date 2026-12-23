using TypingNeko.Application.Contracts;

namespace TypingNeko.Application.Services;

public sealed class DailyPracticeCalendar(TimeProvider timeProvider)
{
    public static DateOnly MondayOf(DateOnly date)
    {
        var daysSinceMonday = ((int)date.DayOfWeek + 6) % 7;
        return date.AddDays(-daysSinceMonday);
    }

    public static IReadOnlyList<DateOnly> GetWeek(DateOnly monday)
    {
        monday = MondayOf(monday);
        return Enumerable.Range(0, 7).Select(monday.AddDays).ToArray();
    }

    public (DateOnly Today, string ResolvedTimeZoneId) GetLocalToday(string? timeZoneId)
    {
        var zone = ResolveTimeZone(timeZoneId);
        var now = timeProvider.GetUtcNow();
        var localNow = TimeZoneInfo.ConvertTime(now, zone);
        return (DateOnly.FromDateTime(localNow.DateTime), zone.Id);
    }

    public void EnsureNotFuture(DateOnly date, string? timeZoneId)
    {
        var (today, _) = GetLocalToday(timeZoneId);
        if (date > today)
        {
            throw new InvalidOperationException("Future daily practice dates are not available yet.");
        }
    }

    public DailyPracticeDateRange GetUtcDateRange(DateOnly date, string? timeZoneId)
    {
        var zone = ResolveTimeZone(timeZoneId);
        var start = new DateTime(date.Year, date.Month, date.Day, 0, 0, 0, DateTimeKind.Unspecified);
        var next = date.AddDays(1);
        var end = new DateTime(next.Year, next.Month, next.Day, 0, 0, 0, DateTimeKind.Unspecified);
        var startUtc = TimeZoneInfo.ConvertTimeToUtc(start, zone);
        var endUtc = TimeZoneInfo.ConvertTimeToUtc(end, zone);
        return new DailyPracticeDateRange(new DateTimeOffset(startUtc, TimeSpan.Zero), new DateTimeOffset(endUtc, TimeSpan.Zero), zone.Id);
    }

    public DailyPracticeDateRange CreateLocalDateRange(DateOnly date, string? timeZoneId)
        => GetUtcDateRange(date, timeZoneId);

    public DailyPracticeDateRange GetLocalDateRange(DateOnly date, string? timeZoneId)
        => GetUtcDateRange(date, timeZoneId);

    private static TimeZoneInfo ResolveTimeZone(string? timeZoneId)
    {
        if (string.IsNullOrWhiteSpace(timeZoneId)) return TimeZoneInfo.Utc;
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.Utc;
        }
        catch (InvalidTimeZoneException)
        {
            return TimeZoneInfo.Utc;
        }
    }
}
