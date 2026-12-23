using Microsoft.EntityFrameworkCore;
using TypingNeko.Application.Services;
using TypingNeko.Domain.Entities;
using TypingNeko.Domain.Enums;
using TypingNeko.Domain.Services;
using TypingNeko.Infrastructure.Persistence;

namespace TypingNeko.Application.Tests;

public sealed class AnnotationCommentServiceTests
{
    [Fact]
    public async Task OrdinaryPracticeReturnsOnlyLearnerCommentsAndDeduplicates()
    {
        var options = new DbContextOptionsBuilder<TypingNekoDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;
        await using var db = new TypingNekoDbContext(options);
        await db.Database.OpenConnectionAsync();
        await db.Database.EnsureCreatedAsync();

        var learnerId = Guid.NewGuid();
        var entry = new VocabularyEntry
        {
            LearnerId = learnerId,
            GroupId = "room-a",
            DisplayText = "resilience",
            NormalizedText = TypingRules.Normalize("resilience")
        };
        var session = new PracticeSession { LearnerId = learnerId, GroupId = "room-a", Status = SessionStatus.Active };
        db.HypothesisConnections.Add(new HypothesisConnection { LearnerId = learnerId, HypothesisUserId = "acct:learner@example" });
        db.VocabularyEntries.Add(entry);
        db.PracticeSessions.Add(session);
        db.HypothesisAnnotations.AddRange(
            new HypothesisAnnotation { Id = "a", LearnerId = learnerId, GroupId = "room-a", Uri = "https://a", HighlightText = "resilience", AuthorId = "acct:learner@example", CommentText = "Remember the recovery." },
            new HypothesisAnnotation { Id = "b", LearnerId = learnerId, GroupId = "room-a", Uri = "https://b", HighlightText = "resilience", AuthorId = "acct:learner@example", CommentText = " Remember the recovery. " },
            new HypothesisAnnotation { Id = "c", LearnerId = learnerId, GroupId = "room-a", Uri = "https://c", HighlightText = "resilience", AuthorId = "acct:learner@example", CommentText = "   " },
            new HypothesisAnnotation { Id = "d", LearnerId = learnerId, GroupId = "room-a", Uri = "https://d", HighlightText = "resilience", AuthorId = "acct:other@example", CommentText = "Private note" });
        await db.SaveChangesAsync();

        var result = await new AnnotationCommentService(db).LoadForSessionAsync(session.Id, learnerId, [entry.Id]);

        Assert.Equal(["Remember the recovery."], result[entry.Id]);
    }

    [Fact]
    public async Task DailyPracticeReturnsOnlyExactSourceAnnotationComment()
    {
        var options = new DbContextOptionsBuilder<TypingNekoDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;
        await using var db = new TypingNekoDbContext(options);
        await db.Database.OpenConnectionAsync();
        await db.Database.EnsureCreatedAsync();

        var learnerId = Guid.NewGuid();
        var assignment = new DailyPracticeAssignment { LearnerId = learnerId, GroupId = "room-a", PracticeDate = DateOnly.FromDateTime(DateTime.UtcNow) };
        var word = new DailyPracticeAssignmentWord { AssignmentId = assignment.Id, SourceAnnotationId = "source-a", DisplayTextSnapshot = "word", Ordinal = 0 };
        var session = new PracticeSession { LearnerId = learnerId, GroupId = "room-a", Status = SessionStatus.Active, DailyPracticeAssignmentId = assignment.Id };
        db.DailyPracticeAssignments.Add(assignment);
        db.DailyPracticeAssignmentWords.Add(word);
        db.PracticeSessions.Add(session);
        db.HypothesisConnections.Add(new HypothesisConnection { LearnerId = learnerId, HypothesisUserId = "acct:learner@example" });
        db.HypothesisAnnotations.AddRange(
            new HypothesisAnnotation { Id = "source-a", LearnerId = learnerId, GroupId = "room-a", HighlightText = "word", AuthorId = "acct:learner@example", CommentText = "Exact source comment" },
            new HypothesisAnnotation { Id = "source-b", LearnerId = learnerId, GroupId = "room-a", HighlightText = "word", AuthorId = "acct:learner@example", CommentText = "Another source comment" });
        await db.SaveChangesAsync();

        var result = await new AnnotationCommentService(db).LoadForSessionAsync(session.Id, learnerId, [word.Id]);

        Assert.Equal(["Exact source comment"], result[word.Id]);
    }
}
