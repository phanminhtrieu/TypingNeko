using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TypingNeko.Application.Services;
using TypingNeko.Domain.Entities;
using TypingNeko.Infrastructure.Persistence;

namespace TypingNeko.Application.Tests;

public sealed class VocabularyTagServiceTests
{
    [Fact]
    public async Task GetTagsAsync_InitializesUnconfiguredWorkspaceButPreservesExplicitEmptyList()
    {
        await using var db = await CreateDbAsync();
        var learnerId = Guid.NewGuid();
        db.Learners.AddRange(
            new Learner { Id = learnerId, GoogleSubject = "subject-a" },
            new Learner { Id = Guid.NewGuid(), GoogleSubject = "subject-b", VocabularyTagsJson = "[]" });
        await db.SaveChangesAsync();
        var service = new VocabularyTagService(db);

        var defaults = await service.GetTagsAsync(learnerId);
        var explicitEmptyLearner = await db.Learners.SingleAsync(x => x.GoogleSubject == "subject-b");
        var empty = await service.GetTagsAsync(explicitEmptyLearner.Id);

        Assert.Equal(["vocab"], defaults);
        Assert.Equal("[\"vocab\"]", (await db.Learners.FindAsync(learnerId))!.VocabularyTagsJson);
        Assert.Empty(empty);
        Assert.Equal("[]", explicitEmptyLearner.VocabularyTagsJson);
    }

    [Fact]
    public async Task AddEditDeleteAsync_TrimsValidatesAndAllowsDeletingFinalTag()
    {
        await using var db = await CreateDbAsync();
        var learnerId = Guid.NewGuid();
        db.Learners.Add(new Learner { Id = learnerId, GoogleSubject = "subject-a", VocabularyTagsJson = "[]" });
        await db.SaveChangesAsync();
        var service = new VocabularyTagService(db);

        var added = await service.AddAsync(learnerId, " reading-list ");
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.AddAsync(learnerId, "READING-LIST"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.AddAsync(learnerId, "   "));
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.AddAsync(learnerId, new string('x', 101)));
        var edited = await service.UpdateAsync(learnerId, 0, "review-later");
        var deleted = await service.DeleteAsync(learnerId, 0);

        Assert.Equal(["reading-list"], added);
        Assert.Equal(["review-later"], edited);
        Assert.Empty(deleted);
        Assert.Equal("[]", (await db.Learners.FindAsync(learnerId))!.VocabularyTagsJson);
    }

    [Fact]
    public async Task TagsAreIsolatedByLearner()
    {
        await using var db = await CreateDbAsync();
        var firstId = Guid.NewGuid();
        var secondId = Guid.NewGuid();
        db.Learners.AddRange(
            new Learner { Id = firstId, GoogleSubject = "subject-a", VocabularyTagsJson = "[\"alpha\"]" },
            new Learner { Id = secondId, GoogleSubject = "subject-b", VocabularyTagsJson = "[\"beta\"]" });
        await db.SaveChangesAsync();
        var service = new VocabularyTagService(db);

        await service.DeleteAsync(firstId, 0);

        Assert.Empty(await service.GetTagsAsync(firstId));
        Assert.Equal(["beta"], await service.GetTagsAsync(secondId));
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
