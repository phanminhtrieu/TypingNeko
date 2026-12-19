using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using TypingNeko.Domain.Entities;
using TypingNeko.Application.Services;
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
        var annotationId = "existing-annotation";
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO Learners (Id, DisplayName, SettingsJson, CreatedAtUtc)
            VALUES ({learnerId}, 'Existing learner', NULL, '2026-12-14T00:00:00Z');
            INSERT INTO VocabularyEntries (Id, LearnerId, DisplayText, NormalizedText, IsActive, IsPhraseConfirmed, RemovedAtUtc, FirstImportedAtUtc)
            VALUES ({entryId}, {learnerId}, 'resilience', 'resilience', 1, 0, NULL, '2026-12-14T00:00:00Z');
            INSERT INTO HypothesisAnnotations (Id, LearnerId, Uri, HighlightText, TagsJson, UpdatedAtUtc, LastObservedAtUtc)
            VALUES ({annotationId}, {learnerId}, 'https://example.com/article', 'resilience', '[]', '2026-12-14T00:00:00Z', '2026-12-14T00:00:00Z');
            INSERT INTO PracticeSessions (Id, LearnerId, StartedAtUtc, CompletedAtUtc, Status, WordsAttempted, WordsCompleted, AccuracyPercent, ElapsedMilliseconds)
            VALUES ({sessionId}, {learnerId}, '2026-12-14T00:00:00Z', NULL, 0, 0, 0, 100, 0);
            """);

        await migrator.MigrateAsync();

        var entry = await db.VocabularyEntries.SingleAsync();
        var session = await db.PracticeSessions.SingleAsync();
        var learner = await db.Learners.SingleAsync();
        var annotation = await db.HypothesisAnnotations.SingleAsync();
        Assert.Equal(HypothesisRoom.LegacyGroupId, entry.GroupId);
        Assert.True(entry.IsActive);
        Assert.Null(session.GroupId);
        Assert.Null(session.DailyPracticeAssignmentId);
        Assert.Equal(sessionId, session.Id);
        Assert.Equal(annotationId, annotation.Id);
        Assert.Equal("https://example.com/article", annotation.Uri);
        Assert.Equal("resilience", annotation.HighlightText);
        Assert.Equal(HypothesisContextStatus.NotRequested, annotation.ContextStatus ?? HypothesisContextStatus.NotRequested);
        Assert.False(AnnotationContextCachePolicy.IsFresh(annotation, DateTimeOffset.UtcNow));
        Assert.Null(learner.GoogleSubject);
        Assert.Null(learner.GoogleEmail);
        Assert.Equal("[\"vocab\"]", learner.VocabularyTagsJson);
    }

    [Fact]
    public void PostgreSqlMigrationAssembly_ContainsDailyPracticeAndWorkspaceMigrations()
    {
        var options = new DbContextOptionsBuilder<TypingNekoDbContext>()
            .UseNpgsql("Host=localhost;Database=typingneko;Username=test;Password=test", postgres =>
                postgres.MigrationsAssembly("TypingNeko.Infrastructure.PostgresMigrations"))
            .Options;
        using var db = new TypingNekoDbContext(options);
        var migrationIds = db.GetService<IMigrationsAssembly>().Migrations.Keys.ToArray();
        var model = db.Model.FindEntityType(typeof(Learner))!;
        var annotation = db.Model.FindEntityType(typeof(HypothesisAnnotation))!;

        Assert.Contains("20261215170000_GoogleUserIdentity", migrationIds);
        Assert.Contains("20261215171000_HypothesisConnectionCredentials", migrationIds);
        Assert.Contains("20261215172000_LearnerVocabularyTags", migrationIds);
        Assert.Contains("20261219065920_AddAnnotationContextCache", migrationIds);
        Assert.Contains(migrationIds, x => x.EndsWith("_AddDailyPracticeAssignments", StringComparison.Ordinal));
        Assert.NotNull(db.Model.FindEntityType(typeof(DailyPracticeAssignment)));
        Assert.NotNull(db.Model.FindEntityType(typeof(DailyPracticeAssignmentWord)));
        Assert.NotNull(db.Model.FindEntityType(typeof(PracticeSession))!.FindProperty(nameof(PracticeSession.DailyPracticeAssignmentId)));
        Assert.NotNull(model.FindProperty(nameof(Learner.GoogleSubject)));
        Assert.NotNull(model.FindProperty(nameof(Learner.VocabularyTagsJson)));
        Assert.NotNull(db.Model.FindEntityType(typeof(HypothesisConnection))!.FindProperty(nameof(HypothesisConnection.ProtectedApiToken)));

        foreach (var propertyName in new[]
                 {
                     nameof(HypothesisAnnotation.SelectorPrefix),
                     nameof(HypothesisAnnotation.SelectorSuffix),
                     nameof(HypothesisAnnotation.ContextStatus),
                     nameof(HypothesisAnnotation.ContextSentence),
                     nameof(HypothesisAnnotation.ContextMatchStart),
                     nameof(HypothesisAnnotation.ContextMatchLength),
                     nameof(HypothesisAnnotation.ContextFetchedAtUtc)
                 })
        {
            Assert.NotNull(annotation.FindProperty(propertyName));
            Assert.True(annotation.FindProperty(propertyName)!.IsNullable);
        }

        Assert.Equal(500, annotation.FindProperty(nameof(HypothesisAnnotation.SelectorPrefix))!.GetMaxLength());
        Assert.Equal(500, annotation.FindProperty(nameof(HypothesisAnnotation.SelectorSuffix))!.GetMaxLength());
        Assert.Equal(20, annotation.FindProperty(nameof(HypothesisAnnotation.ContextStatus))!.GetMaxLength());
        Assert.Equal(2000, annotation.FindProperty(nameof(HypothesisAnnotation.ContextSentence))!.GetMaxLength());
    }
}
