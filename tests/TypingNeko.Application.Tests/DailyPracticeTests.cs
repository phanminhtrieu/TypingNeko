using Microsoft.EntityFrameworkCore;
using TypingNeko.Application.Services;
using TypingNeko.Domain.Entities;
using TypingNeko.Domain.Services;
using TypingNeko.Infrastructure.Persistence;

namespace TypingNeko.Application.Tests;

public sealed class DailyPracticeTests
{
    [Fact]
    public void Calendar_UsesMondayWeeksAndSevenCalendarDaysAcrossYearBoundary()
    {
        var monday = DailyPracticeCalendar.MondayOf(new DateOnly(2027, 1, 1));
        var week = DailyPracticeCalendar.GetWeek(monday);

        Assert.Equal(new DateOnly(2026, 12, 28), monday);
        Assert.Equal(7, week.Count);
        Assert.Equal(new DateOnly(2027, 1, 3), week[^1]);
    }

    [Fact]
    public async Task GetSectionAsync_ReusesSnapshotAfterVocabularyChanges_AndScopesByRoom()
    {
        await using var db = await CreateDatabaseAsync();
        var learnerId = Guid.NewGuid();
        var first = NewEntry(learnerId, "room-a", "resilience");
        var second = NewEntry(learnerId, "room-a", "serendipity");
        var otherRoom = NewEntry(learnerId, "room-b", "different");
        db.VocabularyEntries.AddRange(first, second, otherRoom);
        await db.SaveChangesAsync();
        var service = NewService(db);
        var date = new DateOnly(2026, 12, 20);

        var original = await service.GetSectionAsync(learnerId, "room-a", date, "UTC");
        Assert.NotNull(original);
        Assert.Equal(2, original.WordCount);

        first.DisplayText = "changed later";
        first.IsActive = false;
        await db.SaveChangesAsync();

        var repeated = await service.GetSectionAsync(learnerId, "room-a", date, "UTC");
        var isolated = await service.GetSectionAsync(learnerId, "room-b", date, "UTC");

        Assert.NotNull(repeated);
        Assert.Equal(original.AssignmentId, repeated.AssignmentId);
        Assert.Equal(original.Words.Select(x => x.DisplayText).Order(), repeated.Words.Select(x => x.DisplayText).Order());
        Assert.DoesNotContain("changed later", repeated.Words.Select(x => x.DisplayText));
        Assert.NotNull(isolated);
        Assert.NotEqual(original.AssignmentId, isolated.AssignmentId);
        Assert.Equal("different", Assert.Single(isolated.Words).DisplayText);
    }

    [Fact]
    public async Task StartAsync_RejectsFutureDateAndEmptyRoomWithoutCreatingSession()
    {
        await using var db = await CreateDatabaseAsync();
        var service = NewService(db);
        var learnerId = Guid.NewGuid();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.StartAsync(learnerId, "room-a", new DateOnly(2026, 12, 21), "UTC"));
        Assert.Null(await service.StartAsync(learnerId, "room-a", new DateOnly(2026, 12, 20), "UTC"));
        Assert.Empty(await db.PracticeSessions.ToListAsync());
    }

    [Fact]
    public async Task DailySession_CannotCompleteUntilEveryAssignedWordHasBeenTyped()
    {
        await using var db = await CreateDatabaseAsync();
        var learnerId = Guid.NewGuid();
        var first = NewEntry(learnerId, "room-a", "resilience");
        var second = NewEntry(learnerId, "room-a", "serendipity");
        db.VocabularyEntries.AddRange(first, second);
        await db.SaveChangesAsync();
        var daily = NewService(db);
        var started = await daily.StartAsync(learnerId, "room-a", new DateOnly(2026, 12, 20), "UTC");
        Assert.NotNull(started);
        var practice = new PracticeSessionService(db);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => practice.CompleteAsync(started.SessionId, learnerId));
        foreach (var word in started.Words)
            await practice.SubmitAttemptAsync(started.SessionId, learnerId, word.Id, word.DisplayText);

        var completed = await practice.CompleteAsync(started.SessionId, learnerId);

        Assert.Equal(2, completed.WordsCompleted);
        var schedule = await daily.GetScheduleAsync(learnerId, "room-a", new DateOnly(2026, 12, 14), new DateOnly(2026, 12, 20), "UTC");
        Assert.True(schedule.Days.Single(x => x.Date == new DateOnly(2026, 12, 20)).IsCompleted);
    }

    [Fact]
    public async Task DailySession_AcceptsMixedCaseText()
    {
        await using var db = await CreateDatabaseAsync();
        var learnerId = Guid.NewGuid();
        db.VocabularyEntries.Add(NewEntry(learnerId, "room-a", "Perhaps"));
        await db.SaveChangesAsync();

        var daily = NewService(db);
        var started = await daily.StartAsync(learnerId, "room-a", new DateOnly(2026, 12, 20), "UTC");
        Assert.NotNull(started);

        var practice = new PracticeSessionService(db);
        var word = Assert.Single(started.Words);
        var attempt = await practice.SubmitAttemptAsync(started.SessionId, learnerId, word.Id, "perhaps");

        Assert.True(attempt.Completed);
        var completed = await practice.CompleteAsync(started.SessionId, learnerId);
        Assert.Equal(1, completed.WordsCompleted);
    }

    private static async Task<TypingNekoDbContext> CreateDatabaseAsync()
    {
        var options = new DbContextOptionsBuilder<TypingNekoDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;
        var db = new TypingNekoDbContext(options);
        await db.Database.OpenConnectionAsync();
        await db.Database.EnsureCreatedAsync();
        return db;
    }

    private static DailyPracticeService NewService(TypingNekoDbContext db)
        => new(db, new DailyPracticeCalendar(new FixedTimeProvider(new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero))));

    private static VocabularyEntry NewEntry(Guid learnerId, string groupId, string text) => new()
    {
        LearnerId = learnerId,
        GroupId = groupId,
        DisplayText = text,
        NormalizedText = TypingRules.Normalize(text),
        IsActive = true
    };

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
