using Microsoft.EntityFrameworkCore;
using TypingNeko.Application.Services;
using TypingNeko.Domain.Entities;
using TypingNeko.Domain.Services;
using TypingNeko.Infrastructure.Persistence;
using Xunit;

namespace TypingNeko.Application.Tests;

public sealed class PracticeSessionTests
{
    [Fact]
    public async Task StartAsync_StoresRoomAndRejectsEntriesFromAnotherRoom()
    {
        var options = new DbContextOptionsBuilder<TypingNekoDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;
        await using var db = new TypingNekoDbContext(options);
        await db.Database.OpenConnectionAsync();
        await db.Database.EnsureCreatedAsync();
        var learnerId = Guid.NewGuid();
        var otherLearnerId = Guid.NewGuid();
        var roomAEntry = NewEntry(learnerId, "room-a", "resilience");
        var roomBEntry = NewEntry(learnerId, "room-b", "serendipity");
        var otherLearnerEntry = NewEntry(otherLearnerId, "room-a", "private word");
        db.VocabularyEntries.AddRange(roomAEntry, roomBEntry, otherLearnerEntry);
        await db.SaveChangesAsync();
        var service = new PracticeSessionService(db);

        var session = await service.StartAsync(learnerId, "room-a", [roomAEntry.Id]);

        Assert.NotEqual(Guid.Empty, session.SessionId);
        Assert.Equal("room-a", (await db.PracticeSessions.SingleAsync()).GroupId);
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.StartAsync(learnerId, "room-a", [roomAEntry.Id, roomBEntry.Id]));

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.StartAsync(learnerId, "room-a", [otherLearnerEntry.Id]));

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.SubmitAttemptAsync(session.SessionId, learnerId, otherLearnerEntry.Id, "private word"));
    }

    [Fact]
    public async Task CompleteAsync_RepeatedCallReturnsStoredCompletedSummary()
    {
        var options = new DbContextOptionsBuilder<TypingNekoDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;
        await using var db = new TypingNekoDbContext(options);
        await db.Database.OpenConnectionAsync();
        await db.Database.EnsureCreatedAsync();
        var learnerId = Guid.NewGuid();
        var entry = NewEntry(learnerId, "room-a", "resilience");
        db.VocabularyEntries.Add(entry);
        await db.SaveChangesAsync();
        var service = new PracticeSessionService(db);
        var started = await service.StartAsync(learnerId, "room-a", [entry.Id]);
        await service.SubmitAttemptAsync(started.SessionId, learnerId, entry.Id, "resilience");

        var firstResult = await service.CompleteAsync(started.SessionId, learnerId);
        var repeatedResult = await service.CompleteAsync(started.SessionId, learnerId);

        Assert.Equal(firstResult, repeatedResult);
        Assert.Equal(1, repeatedResult.WordsAttempted);
        Assert.Equal(1, repeatedResult.WordsCompleted);
    }

    private static VocabularyEntry NewEntry(Guid learnerId, string groupId, string text) => new()
    {
        LearnerId = learnerId,
        GroupId = groupId,
        DisplayText = text,
        NormalizedText = TypingRules.Normalize(text),
        IsActive = true
    };
}
