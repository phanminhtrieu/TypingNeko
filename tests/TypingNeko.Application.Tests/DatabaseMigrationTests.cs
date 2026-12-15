using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using TypingNeko.Domain.Entities;
using TypingNeko.Infrastructure.Persistence;
using Xunit;

namespace TypingNeko.Application.Tests;

public sealed class DatabaseMigrationTests
{
    [Fact]
    public async Task RoomMigration_PreservesExistingVocabularyAndPracticeHistory()
    {
        var options = new DbContextOptionsBuilder<TypingNekoDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;
        await using var db = new TypingNekoDbContext(options);
        await db.Database.OpenConnectionAsync();
        var migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync("20261214102035_InitialCreate");

        var learnerId = Guid.NewGuid();
        var entryId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO Learners (Id, DisplayName, SettingsJson, CreatedAtUtc)
            VALUES ({learnerId}, 'Existing learner', NULL, '2026-12-14T00:00:00Z');
            INSERT INTO VocabularyEntries (Id, LearnerId, DisplayText, NormalizedText, IsActive, IsPhraseConfirmed, RemovedAtUtc, FirstImportedAtUtc)
            VALUES ({entryId}, {learnerId}, 'resilience', 'resilience', 1, 0, NULL, '2026-12-14T00:00:00Z');
            INSERT INTO PracticeSessions (Id, LearnerId, StartedAtUtc, CompletedAtUtc, Status, WordsAttempted, WordsCompleted, AccuracyPercent, ElapsedMilliseconds)
            VALUES ({sessionId}, {learnerId}, '2026-12-14T00:00:00Z', NULL, 0, 0, 0, 100, 0);
            """);

        await migrator.MigrateAsync();

        var entry = await db.VocabularyEntries.SingleAsync();
        var session = await db.PracticeSessions.SingleAsync();
        var learner = await db.Learners.SingleAsync();
        Assert.Equal(HypothesisRoom.LegacyGroupId, entry.GroupId);
        Assert.True(entry.IsActive);
        Assert.Null(session.GroupId);
        Assert.Equal(sessionId, session.Id);
        Assert.Null(learner.GoogleSubject);
        Assert.Null(learner.GoogleEmail);
        Assert.Equal("[\"vocab\"]", learner.VocabularyTagsJson);
    }

    [Fact]
    public void PostgreSqlMigrationAssembly_ContainsGoogleAndWorkspaceSettingsMigrations()
    {
        var options = new DbContextOptionsBuilder<TypingNekoDbContext>()
            .UseNpgsql("Host=localhost;Database=typingneko;Username=test;Password=test", postgres =>
                postgres.MigrationsAssembly("TypingNeko.Infrastructure.PostgresMigrations"))
            .Options;
        using var db = new TypingNekoDbContext(options);
        var migrationIds = db.GetService<IMigrationsAssembly>().Migrations.Keys.ToArray();
        var model = db.Model.FindEntityType(typeof(Learner))!;

        Assert.Contains("20261215170000_GoogleUserIdentity", migrationIds);
        Assert.Contains("20261215171000_HypothesisConnectionCredentials", migrationIds);
        Assert.Contains("20261215172000_LearnerVocabularyTags", migrationIds);
        Assert.NotNull(model.FindProperty(nameof(Learner.GoogleSubject)));
        Assert.NotNull(model.FindProperty(nameof(Learner.VocabularyTagsJson)));
        Assert.NotNull(db.Model.FindEntityType(typeof(HypothesisConnection))!.FindProperty(nameof(HypothesisConnection.ProtectedApiToken)));
    }
}
