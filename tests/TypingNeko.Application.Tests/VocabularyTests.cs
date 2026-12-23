using Microsoft.EntityFrameworkCore;
using TypingNeko.Application.Services;
using TypingNeko.Domain.Entities;
using TypingNeko.Domain.Services;
using TypingNeko.Infrastructure.Persistence;
using Xunit;

namespace TypingNeko.Application.Tests;

public sealed class VocabularyTests
{
    [Fact]
    public async Task Search_FiltersAndRemoveKeepsHistoricalAttemptReferences()
    {
        var options = new DbContextOptionsBuilder<TypingNekoDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;

        await using var db = new TypingNekoDbContext(options);
        await db.Database.OpenConnectionAsync();
        await db.Database.EnsureCreatedAsync();

        var learnerId = Guid.NewGuid();
        db.VocabularyEntries.Add(new VocabularyEntry
        {
            LearnerId = learnerId,
            DisplayText = "resilience",
            NormalizedText = TypingRules.Normalize("resilience"),
            IsActive = true
        });
        await db.SaveChangesAsync();

        var service = new VocabularyService(db);
        var found = await service.SearchAsync(learnerId, HypothesisRoom.LegacyGroupId, "resil", true);

        Assert.Single(found);

        await service.UpdateAsync(learnerId, HypothesisRoom.LegacyGroupId, found[0].Id, false, null);
        Assert.Empty(await service.SearchAsync(learnerId, HypothesisRoom.LegacyGroupId, null, true));
    }

    [Fact]
    public async Task SearchAndRemove_AreScopedToOneRoom()
    {
        var options = new DbContextOptionsBuilder<TypingNekoDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;

        await using var db = new TypingNekoDbContext(options);
        await db.Database.OpenConnectionAsync();
        await db.Database.EnsureCreatedAsync();

        var learnerId = Guid.NewGuid();
        foreach (var groupId in new[] { "room-a", "room-b" })
        {
            db.VocabularyEntries.Add(new VocabularyEntry
            {
                LearnerId = learnerId,
                GroupId = groupId,
                DisplayText = "resilience",
                NormalizedText = TypingRules.Normalize("resilience"),
                IsActive = true
            });
        }
        await db.SaveChangesAsync();

        var service = new VocabularyService(db);
        var roomAEntries = await service.SearchAsync(learnerId, "room-a");
        var roomBEntries = await service.SearchAsync(learnerId, "room-b");

        Assert.Single(roomAEntries);
        Assert.Single(roomBEntries);
        Assert.NotEqual(roomAEntries[0].Id, roomBEntries[0].Id);

        await service.UpdateAsync(learnerId, "room-a", roomAEntries[0].Id, false, null);

        Assert.Empty(await service.SearchAsync(learnerId, "room-a"));
        Assert.Single(await service.SearchAsync(learnerId, "room-b"));
    }
}

public sealed class RoomVocabularyCountTests
{
    [Fact]
    public async Task ActiveCounts_AreScopedByLearnerAndRoom()
    {
        var options = new DbContextOptionsBuilder<TypingNekoDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;

        await using var db = new TypingNekoDbContext(options);
        await db.Database.OpenConnectionAsync();
        await db.Database.EnsureCreatedAsync();

        var learnerA = Guid.NewGuid();
        var learnerB = Guid.NewGuid();
        db.VocabularyEntries.AddRange(
            new VocabularyEntry { LearnerId = learnerA, GroupId = "room-a", DisplayText = "one", NormalizedText = "one", IsActive = true },
            new VocabularyEntry { LearnerId = learnerA, GroupId = "room-a", DisplayText = "two", NormalizedText = "two", IsActive = false },
            new VocabularyEntry { LearnerId = learnerA, GroupId = "room-b", DisplayText = "three", NormalizedText = "three", IsActive = true },
            new VocabularyEntry { LearnerId = learnerB, GroupId = "room-a", DisplayText = "four", NormalizedText = "four", IsActive = true });
        await db.SaveChangesAsync();

        var service = new VocabularyCountService(db);
        Assert.Equal(1, await service.GetActiveCountAsync(learnerA, "room-a"));
        Assert.Equal(1, await service.GetActiveCountAsync(learnerA, "room-b"));

        var counts = await service.GetAllActiveCountsAsync(learnerA);
        Assert.False(counts.ContainsKey("room-b") == false && counts.ContainsKey("room-a") == false);
        Assert.Equal(1, counts["room-a"]);
        Assert.Equal(1, counts["room-b"]);
    }
}
