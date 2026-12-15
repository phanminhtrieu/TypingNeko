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
