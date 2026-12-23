using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using TypingNeko.Application.Services;
using TypingNeko.Domain.Entities;
using TypingNeko.Domain.Enums;
using TypingNeko.Domain.Services;
using TypingNeko.Infrastructure.Persistence;

namespace TypingNeko.Application.Tests;

public sealed class DailyPracticeTests
{
    [Fact]
    public async Task Assignments_PersistLegacyAndDistinctTagSelectionKeysWithLinkedSessions()
    {
        await using var db = await CreateDatabaseAsync();
        var learnerId = Guid.NewGuid();
        var date = new DateOnly(2026, 12, 20);
        var legacy = new DailyPracticeAssignment
        {
            LearnerId = learnerId,
            GroupId = "room-a",
            PracticeDate = date,
            TimeZoneId = "UTC",
            Words = [new DailyPracticeAssignmentWord { SourceAnnotationId = "old-word", Ordinal = 0, DisplayTextSnapshot = "legacy" }],
            Sessions = [new PracticeSession { LearnerId = learnerId, GroupId = "room-a", Status = SessionStatus.Completed }]
        };
        var filtered = new DailyPracticeAssignment
        {
            LearnerId = learnerId,
            GroupId = "room-a",
            PracticeDate = date,
            TimeZoneId = "UTC",
            TagSelectionKey = new string('a', 64),
            SelectedTagsJson = "[\"chess\"]",
            Words = [new DailyPracticeAssignmentWord { SourceAnnotationId = "new-word", Ordinal = 0, DisplayTextSnapshot = "checkmate" }],
            Sessions = [new PracticeSession { LearnerId = learnerId, GroupId = "room-a", Status = SessionStatus.Active }]
        };
        db.DailyPracticeAssignments.AddRange(legacy, filtered);
        await db.SaveChangesAsync();

        var assignments = await db.DailyPracticeAssignments
            .Include(x => x.Words)
            .Include(x => x.Sessions)
            .Where(x => x.LearnerId == learnerId && x.GroupId == "room-a" && x.PracticeDate == date)
            .ToListAsync();

        Assert.Equal(2, assignments.Count);
        var storedLegacy = Assert.Single(assignments, x => x.Id == legacy.Id);
        Assert.Equal("legacy", storedLegacy.TagSelectionKey);
        Assert.Equal("[]", storedLegacy.SelectedTagsJson);
        Assert.Equal("legacy", Assert.Single(storedLegacy.Words).DisplayTextSnapshot);
        Assert.Equal(SessionStatus.Completed, Assert.Single(storedLegacy.Sessions).Status);
        var storedFiltered = Assert.Single(assignments, x => x.Id == filtered.Id);
        Assert.Equal(new string('a', 64), storedFiltered.TagSelectionKey);
        Assert.Equal("[\"chess\"]", storedFiltered.SelectedTagsJson);
        Assert.Equal(SessionStatus.Active, Assert.Single(storedFiltered.Sessions).Status);
    }

    [Fact]
    public async Task TagSelectionMigration_PreservesLegacyAssignmentWordsSessionsAndAttempts()
    {
        var options = new DbContextOptionsBuilder<TypingNekoDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;
        await using var db = new TypingNekoDbContext(options);
        await db.Database.OpenConnectionAsync();
        var migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync("20261219201019_AddDailyPracticeTargetIdentity");

        var learnerId = Guid.NewGuid();
        var assignmentId = Guid.NewGuid();
        var wordId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        var attemptId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO DailyPracticeAssignments (Id, LearnerId, GroupId, PracticeDate, TimeZoneId, CreatedAtUtc)
            VALUES ({assignmentId}, {learnerId}, {"room-a"}, {new DateOnly(2026, 12, 20)}, {"UTC"}, {now})
            """);
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO DailyPracticeAssignmentWords (Id, AssignmentId, SourceAnnotationId, VocabularyEntryId, Ordinal, DisplayTextSnapshot)
            VALUES ({wordId}, {assignmentId}, {"legacy-source"}, {null}, {0}, {"preserved word"})
            """);
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO PracticeSessions (Id, LearnerId, GroupId, DailyPracticeAssignmentId, StartedAtUtc, CompletedAtUtc, Status, WordsAttempted, WordsCompleted, AccuracyPercent, ElapsedMilliseconds)
            VALUES ({sessionId}, {learnerId}, {"room-a"}, {assignmentId}, {now}, {now}, {(int)SessionStatus.Completed}, {1}, {1}, {100m}, {1200L})
            """);
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO PracticeAttempts (Id, SessionId, VocabularyEntryId, DailyPracticeAssignmentWordId, DisplayTextSnapshot, TypedText, AccuracyPercent, ErrorCount, AttemptNumber, Status, Completed, StartedAtUtc, CompletedAtUtc)
            VALUES ({attemptId}, {sessionId}, {Guid.NewGuid()}, {wordId}, {"preserved word"}, {"preserved word"}, {100m}, {0}, {1}, {0}, {true}, {now}, {now})
            """);

        await migrator.MigrateAsync();
        db.ChangeTracker.Clear();

        var assignment = await db.DailyPracticeAssignments
            .Include(x => x.Words)
            .Include(x => x.Sessions)
            .SingleAsync(x => x.Id == assignmentId);
        Assert.Equal("legacy", assignment.TagSelectionKey);
        Assert.Equal("[]", assignment.SelectedTagsJson);
        Assert.Equal(wordId, Assert.Single(assignment.Words).Id);
        Assert.Equal("preserved word", assignment.Words[0].DisplayTextSnapshot);
        Assert.Equal(sessionId, Assert.Single(assignment.Sessions).Id);
        Assert.Equal(1, await db.PracticeAttempts.CountAsync(x => x.Id == attemptId));
    }

    [Fact]
    public async Task GetSectionAsync_FiltersBySelectedTagsAndUsesOrderIndependentAssignmentIdentity()
    {
        await using var db = await CreateDatabaseAsync();
        var learnerId = Guid.NewGuid();
        var date = new DateOnly(2026, 12, 20);
        db.Learners.Add(new Learner
        {
            Id = learnerId,
            GoogleSubject = "daily-tag-filter",
            VocabularyTagsJson = "[\"vocab\",\"chess\"]"
        });
        db.HypothesisAnnotations.AddRange(
            NewAnnotation(learnerId, "vocab-word", "resilience", "[\"vocab\"]"),
            NewAnnotation(learnerId, "chess-word", "checkmate", "[\"chess\"]"),
            NewAnnotation(learnerId, "unmatched-word", "unmatched", "[\"other\"]"));
        await db.SaveChangesAsync();
        var service = NewService(db);

        var chess = await service.GetSectionAsync(learnerId, "room-a", date, "UTC", selectedTags: ["chess"]);
        var all = await service.GetSectionAsync(learnerId, "room-a", date, "UTC", selectedTags: ["vocab", "chess"]);
        var allReordered = await service.GetSectionAsync(learnerId, "room-a", date, "UTC", selectedTags: ["CHESS", "vocab"]);

        Assert.NotNull(chess);
        Assert.Equal("checkmate", Assert.Single(chess.Words).DisplayText);
        Assert.NotNull(all);
        Assert.Equal(2, all.WordCount);
        Assert.NotEqual(chess.AssignmentId, all.AssignmentId);
        Assert.NotNull(allReordered);
        Assert.Equal(all.AssignmentId, allReordered.AssignmentId);
        Assert.Equal(all.Words.Select(x => x.DisplayText).Order(), allReordered.Words.Select(x => x.DisplayText).Order());
        Assert.DoesNotContain("unmatched", all.Words.Select(x => x.DisplayText));
    }

    [Fact]
    public async Task GetSectionAsync_RejectsTagsNotConfiguredForLearner()
    {
        await using var db = await CreateDatabaseAsync();
        var learnerId = Guid.NewGuid();
        db.Learners.Add(new Learner
        {
            Id = learnerId,
            GoogleSubject = "daily-tag-validation",
            VocabularyTagsJson = "[\"vocab\"]"
        });
        await db.SaveChangesAsync();
        var service = NewService(db);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.GetSectionAsync(learnerId, "room-a", new DateOnly(2026, 12, 20), "UTC", selectedTags: ["other"]));
    }

    [Fact]
    public async Task TagSelections_KeepSectionProgressIsolatedAndResumeSameSelection()
    {
        await using var db = await CreateDatabaseAsync();
        var learnerId = Guid.NewGuid();
        var date = new DateOnly(2026, 12, 20);
        db.Learners.Add(new Learner
        {
            Id = learnerId,
            GoogleSubject = "daily-tag-progress",
            VocabularyTagsJson = "[\"vocab\",\"chess\"]"
        });
        db.HypothesisAnnotations.AddRange(
            NewAnnotation(learnerId, "vocab-progress", "resilience", "[\"vocab\"]"),
            NewAnnotation(learnerId, "chess-progress", "checkmate", "[\"chess\"]"));
        await db.SaveChangesAsync();
        var daily = NewService(db);

        var vocabStart = await daily.StartAsync(learnerId, "room-a", date, "UTC", selectedTags: ["vocab"]);
        var chessStart = await daily.StartAsync(learnerId, "room-a", date, "UTC", selectedTags: ["chess"]);
        Assert.NotNull(vocabStart);
        Assert.NotNull(chessStart);
        Assert.NotEqual(vocabStart.AssignmentId, chessStart.AssignmentId);
        var practice = new PracticeSessionService(db);
        var vocabWord = Assert.Single(vocabStart.Words);
        await practice.SubmitAttemptAsync(vocabStart.SessionId, learnerId, vocabWord.Id, vocabWord.DisplayText);
        await practice.CompleteAsync(vocabStart.SessionId, learnerId);

        var vocabSchedule = await daily.GetScheduleAsync(learnerId, "room-a", date, date, "UTC", selectedTags: ["VOCAB"]);
        var chessSchedule = await daily.GetScheduleAsync(learnerId, "room-a", date, date, "UTC", selectedTags: ["chess"]);
        var resumedVocab = await daily.GetSectionAsync(learnerId, "room-a", date, "UTC", selectedTags: ["vocab"]);
        var vocabDay = Assert.Single(vocabSchedule.Days, x => x.Date == date);
        var chessDay = Assert.Single(chessSchedule.Days, x => x.Date == date);

        Assert.True(vocabDay.IsCompleted);
        Assert.False(chessDay.IsCompleted);
        Assert.Equal(vocabStart.AssignmentId, vocabDay.AssignmentId);
        Assert.Equal(chessStart.AssignmentId, chessDay.AssignmentId);
        Assert.Equal(vocabStart.AssignmentId, resumedVocab!.AssignmentId);
    }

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

    [Fact]
    public async Task GetSectionAsync_RebuildsTodayWhenNewConfiguredTagMatchesNewAnnotation()
    {
        await using var db = await CreateDatabaseAsync();
        var learnerId = Guid.NewGuid();
        var date = new DateOnly(2026, 12, 20);
        db.Learners.Add(new Learner
        {
            Id = learnerId,
            GoogleSubject = "tag-change-user",
            VocabularyTagsJson = "[\"vocab\",\"chess\"]"
        });
        db.HypothesisAnnotations.AddRange(
            new HypothesisAnnotation
            {
                Id = "annotation-vocab",
                LearnerId = learnerId,
                GroupId = "room-a",
                HighlightText = "resilience",
                TagsJson = "[\"vocab\"]",
                CreatedAtUtc = new DateTimeOffset(2026, 12, 20, 10, 0, 0, TimeSpan.Zero)
            },
            new HypothesisAnnotation
            {
                Id = "annotation-chess",
                LearnerId = learnerId,
                GroupId = "room-a",
                HighlightText = "checkmate",
                TagsJson = "[\"chess\"]",
                CreatedAtUtc = new DateTimeOffset(2026, 12, 20, 10, 0, 0, TimeSpan.Zero)
            });
        db.DailyPracticeAssignments.Add(new DailyPracticeAssignment
        {
            LearnerId = learnerId,
            GroupId = "room-a",
            PracticeDate = date,
            TimeZoneId = "UTC",
            Words =
            [
                new DailyPracticeAssignmentWord
                {
                    SourceAnnotationId = "annotation-vocab",
                    Ordinal = 0,
                    DisplayTextSnapshot = "resilience"
                }
            ],
            Sessions =
            [
                new PracticeSession
                {
                    LearnerId = learnerId,
                    GroupId = "room-a",
                    StartedAtUtc = new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero),
                    Status = SessionStatus.Active
                }
            ]
        });
        await db.SaveChangesAsync();

        var service = NewService(db);

        var initial = await service.GetSectionAsync(learnerId, "room-a", date, "UTC");

        Assert.NotNull(initial);
        Assert.Equal(2, initial.WordCount);
        Assert.Contains(initial.Words, word => word.DisplayText == "checkmate");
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

    private static HypothesisAnnotation NewAnnotation(Guid learnerId, string id, string highlight, string tagsJson) => new()
    {
        Id = id,
        LearnerId = learnerId,
        GroupId = "room-a",
        HighlightText = highlight,
        TagsJson = tagsJson,
        CreatedAtUtc = new DateTimeOffset(2026, 12, 20, 10, 0, 0, TimeSpan.Zero)
    };

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    [Fact]
    public async Task DailySession_RepeatedSuccessfulRetryAttemptDoesNotIncreaseDistinctWordCounts()
    {
        await using var db = await CreateDatabaseAsync();
        var learnerId = Guid.NewGuid();
        var entry = NewEntry(learnerId, "room-a", "resilience");
        db.VocabularyEntries.Add(entry);
        await db.SaveChangesAsync();

        var daily = NewService(db);
        var started = await daily.StartAsync(learnerId, "room-a", new DateOnly(2026, 12, 20), "UTC");
        Assert.NotNull(started);
        var practice = new PracticeSessionService(db);
        var word = Assert.Single(started.Words);

        await practice.SubmitAttemptAsync(started.SessionId, learnerId, word.Id, word.DisplayText);
        await practice.SubmitAttemptAsync(started.SessionId, learnerId, word.Id, word.DisplayText);
        var completed = await practice.CompleteAsync(started.SessionId, learnerId);

        Assert.Equal(1, completed.WordsAttempted);
        Assert.Equal(1, completed.WordsCompleted);
        Assert.Equal(2, await db.PracticeAttempts.CountAsync(x => x.SessionId == started.SessionId && x.Completed));
    }
}
