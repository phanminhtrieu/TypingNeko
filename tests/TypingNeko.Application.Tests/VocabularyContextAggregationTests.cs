using Microsoft.EntityFrameworkCore;
using TypingNeko.Application.Contracts;
using TypingNeko.Application.Services;
using TypingNeko.Domain.Entities;
using TypingNeko.Domain.Enums;
using TypingNeko.Domain.Services;
using TypingNeko.Infrastructure.Hypothesis;
using TypingNeko.Infrastructure.Persistence;

namespace TypingNeko.Application.Tests;

public sealed class VocabularyContextAggregationTests
{
    [Fact]
    public async Task ReturnsLabeledSelectorExcerptWhenSourcePageCannotBeFetched()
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
            DisplayText = "cure",
            NormalizedText = TypingRules.Normalize("cure"),
            IsActive = true
        };
        var session = new PracticeSession
        {
            LearnerId = learnerId,
            GroupId = "room-a",
            Status = SessionStatus.Active
        };
        db.VocabularyEntries.Add(entry);
        db.PracticeSessions.Add(session);
        db.PracticeAttempts.Add(new PracticeAttempt
        {
            SessionId = session.Id,
            VocabularyEntryId = entry.Id,
            DisplayTextSnapshot = "cure",
            TypedText = "cure",
            Completed = true,
            Status = AttemptStatus.Completed
        });
        db.HypothesisAnnotations.Add(new HypothesisAnnotation
        {
            Id = "annotation-1",
            LearnerId = learnerId,
            GroupId = "room-a",
            Uri = "https://example.test/article",
            HighlightText = "cure",
            SelectorPrefix = "Fischer is the perfect ",
            SelectorSuffix = " for this disease, because his games show the opposite.",
            ContextStatus = HypothesisContextStatus.NotRequested
        });
        await db.SaveChangesAsync();

        var service = new VocabularyContextService(db, new FakeSourcePageProvider());
        var result = await service.ResolveAsync(session.Id, learnerId, entry.Id);

        var excerpt = Assert.Single(result.Contexts);
        Assert.Equal("available", result.Status);
        Assert.True(excerpt.IsExcerpt);
        Assert.Equal("Fischer is the perfect cure for this disease, because his games show the opposite.", excerpt.Sentence);
        Assert.Equal("cure", excerpt.Sentence.Substring(excerpt.MatchStart, excerpt.MatchLength));
        Assert.Equal("https://example.test/article", excerpt.SourceUri);
    }

    [Fact]
    public async Task AggregatesMultipleContextsPerRoomAndDeduplicatesIdenticalSentences()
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
            DisplayText = "word",
            NormalizedText = TypingRules.Normalize("word"),
            IsActive = true
        };
        var session = new PracticeSession
        {
            LearnerId = learnerId,
            GroupId = "room-a",
            Status = SessionStatus.Active
        };
        db.VocabularyEntries.Add(entry);
        db.PracticeSessions.Add(session);
        await db.SaveChangesAsync();

        db.PracticeAttempts.Add(new PracticeAttempt
        {
            SessionId = session.Id,
            VocabularyEntryId = entry.Id,
            DisplayTextSnapshot = "word",
            TypedText = "word",
            Completed = true,
            Status = AttemptStatus.Completed
        });
        db.HypothesisAnnotations.AddRange(
            new HypothesisAnnotation
            {
                Id = "z",
                LearnerId = learnerId,
                GroupId = "room-a",
                Uri = "https://z.example.test/article",
                HighlightText = "word",
                SelectorPrefix = "Long preceding quote context ",
                SelectorSuffix = " and trailing quote context.",
                ContextStatus = HypothesisContextStatus.Available,
                ContextSentence = "A word here.",
                ContextMatchStart = 2,
                ContextMatchLength = 4,
                ContextFetchedAtUtc = DateTimeOffset.UtcNow
            },
            new HypothesisAnnotation
            {
                Id = "a",
                LearnerId = learnerId,
                GroupId = "room-a",
                Uri = "https://a.example.test/article",
                HighlightText = "word",
                ContextStatus = HypothesisContextStatus.Available,
                ContextSentence = "A  word here.",
                ContextMatchStart = 3,
                ContextMatchLength = 4,
                ContextFetchedAtUtc = DateTimeOffset.UtcNow
            },
            new HypothesisAnnotation
            {
                Id = "b",
                LearnerId = learnerId,
                GroupId = "room-b",
                Uri = "https://b.example.test/article",
                HighlightText = "word",
                ContextStatus = HypothesisContextStatus.Available,
                ContextSentence = "Different room word.",
                ContextMatchStart = 8,
                ContextMatchLength = 4,
                ContextFetchedAtUtc = DateTimeOffset.UtcNow
            });
        await db.SaveChangesAsync();

        var provider = new FakeSourcePageProvider();
        var service = new VocabularyContextService(db, provider);
        var result = await service.ResolveAsync(session.Id, learnerId, entry.Id);

        Assert.Equal("available", result.Status);
        Assert.Single(result.Contexts);
        Assert.Equal("a", result.Contexts[0].AnnotationId);
        Assert.Equal("https://a.example.test/article", result.Contexts[0].SourceUri);
    }

    [Fact]
    public async Task DailyAssignmentWordResolvesSourceAnnotationContext()
    {
        var options = new DbContextOptionsBuilder<TypingNekoDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;

        await using var db = new TypingNekoDbContext(options);
        await db.Database.OpenConnectionAsync();
        await db.Database.EnsureCreatedAsync();

        var learnerId = Guid.NewGuid();
        var assignment = new DailyPracticeAssignment
        {
            LearnerId = learnerId,
            GroupId = "room-a",
            PracticeDate = new DateOnly(2026, 12, 13),
            TimeZoneId = "UTC"
        };
        var word = new DailyPracticeAssignmentWord
        {
            SourceAnnotationId = "annotation-daily",
            Ordinal = 0,
            DisplayTextSnapshot = "deprives"
        };
        assignment.Words.Add(word);
        db.DailyPracticeAssignments.Add(assignment);

        var session = new PracticeSession
        {
            LearnerId = learnerId,
            GroupId = "room-a",
            DailyPracticeAssignmentId = assignment.Id,
            Status = SessionStatus.Active
        };
        db.PracticeSessions.Add(session);
        db.PracticeAttempts.Add(new PracticeAttempt
        {
            SessionId = session.Id,
            VocabularyEntryId = word.Id,
            DailyPracticeAssignmentWordId = word.Id,
            DisplayTextSnapshot = "deprives",
            TypedText = "deprives",
            Completed = true,
            Status = AttemptStatus.Completed
        });
        db.HypothesisAnnotations.Add(new HypothesisAnnotation
        {
            Id = "annotation-daily",
            LearnerId = learnerId,
            GroupId = "room-a",
            Uri = "https://example.test/article",
            HighlightText = "deprives",
            SelectorPrefix = "The policy ",
            SelectorSuffix = " citizens of choice.",
            ContextStatus = HypothesisContextStatus.Unavailable
        });
        await db.SaveChangesAsync();

        var service = new VocabularyContextService(db, new FakeSourcePageProvider());
        var result = await service.ResolveAsync(session.Id, learnerId, word.Id);

        Assert.Equal("available", result.Status);
        var context = Assert.Single(result.Contexts);
        Assert.True(context.IsExcerpt);
        Assert.Equal("annotation-daily", context.AnnotationId);
    }

    private sealed class FakeSourcePageProvider : ISourcePageProvider
    {
        public Task<SourceSentenceResult> ResolveSentenceAsync(Uri sourceUri, string exact, string? prefix, string? suffix, CancellationToken cancellationToken = default) =>
            Task.FromResult(SourceSentenceResult.Unavailable);

        public Task<IReadOnlyDictionary<string, SourceSentenceResult>> ResolveSentencesAsync(IReadOnlyCollection<SourceQuoteRequest> requests, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyDictionary<string, SourceSentenceResult>>(new Dictionary<string, SourceSentenceResult>());
    }
}
