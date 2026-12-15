using Microsoft.EntityFrameworkCore;
using TypingNeko.Application.Services;
using TypingNeko.Domain.Entities;
using TypingNeko.Infrastructure.Persistence;

namespace TypingNeko.Application.Tests;

public sealed class GoogleWorkspaceServiceTests
{
    [Fact]
    public async Task GetOrCreateAsync_UsesStableGoogleSubjectWhenEmailChanges()
    {
        await using var db = await CreateDbAsync();
        var service = new GoogleWorkspaceService(db);

        var first = await service.GetOrCreateAsync("google-subject-a", "old@example.com", true, null);
        var sameAccount = await service.GetOrCreateAsync("google-subject-a", "new@example.com", true, null);
        var differentAccount = await service.GetOrCreateAsync("google-subject-b", "new@example.com", true, null);

        Assert.Equal(first.Id, sameAccount.Id);
        Assert.Equal("new@example.com", sameAccount.GoogleEmail);
        Assert.NotEqual(first.Id, differentAccount.Id);
        Assert.Equal(2, await db.Learners.CountAsync());
    }

    [Fact]
    public async Task GetOrCreateAsync_OnlyBindsLegacyLearnerToVerifiedDesignatedOwner()
    {
        await using var db = await CreateDbAsync();
        var legacyLearner = new Learner
        {
            Id = GoogleWorkspaceService.LegacyLearnerId,
            DisplayName = "Existing learner"
        };
        db.Learners.Add(legacyLearner);
        await db.SaveChangesAsync();
        var service = new GoogleWorkspaceService(db);

        var unrelatedUser = await service.GetOrCreateAsync(
            "google-subject-other", "other@example.com", true, "owner@example.com");

        Assert.NotEqual(legacyLearner.Id, unrelatedUser.Id);
        Assert.Null((await db.Learners.SingleAsync(x => x.Id == legacyLearner.Id)).GoogleSubject);

        var unverifiedOwner = await service.GetOrCreateAsync(
            "google-subject-unverified", "owner@example.com", false, "owner@example.com");

        Assert.NotEqual(legacyLearner.Id, unverifiedOwner.Id);
        Assert.Null((await db.Learners.SingleAsync(x => x.Id == legacyLearner.Id)).GoogleSubject);

        var owner = await service.GetOrCreateAsync(
            "google-subject-owner", "owner@example.com", true, "owner@example.com");

        Assert.Equal(legacyLearner.Id, owner.Id);
        Assert.Equal("google-subject-owner", owner.GoogleSubject);
        Assert.Equal(3, await db.Learners.CountAsync());
    }

    private static async Task<TypingNekoDbContext> CreateDbAsync()
    {
        var options = new DbContextOptionsBuilder<TypingNekoDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;
        var db = new TypingNekoDbContext(options);
        await db.Database.OpenConnectionAsync();
        await db.Database.EnsureCreatedAsync();
        return db;
    }
}
