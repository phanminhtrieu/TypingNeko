using Microsoft.EntityFrameworkCore;
using TypingNeko.Application.Services;
using TypingNeko.Domain.Entities;
using TypingNeko.Domain.Enums;
using TypingNeko.Domain.Services;
using TypingNeko.Infrastructure.Hypothesis;
using TypingNeko.Infrastructure.Persistence;

namespace TypingNeko.Application.Tests;

public sealed class VocabularyContextServiceTests
{
    [Fact]
    public async Task ResolveAsync_CacheMissFetchesAndPersistsAvailableContext()
    {
        await using var db = await CreateDbAsync();
        var fixture = await SeedPracticeAsync(db, "learner-a", "room-a", "resilience", "annotation-a");
        var sentence = "Building resilience takes time.";
        var matchLength = "resilience".Length;
        var provider = new StubSourcePageProvider(requests => new Dictionary<string, SourceSentenceResult>
        {
            [requests.Single().AnnotationId] = new SourceSentenceResult(sentence, 9, matchLength)
        });
        var service = new VocabularyContextService(db, provider);

        var result = await service.ResolveAsync(fixture.SessionId, fixture.LearnerId, fixture.EntryId);

        var context = Assert.Single(result.Contexts);
        var persisted = await db.HypothesisAnnotations.SingleAsync();
        Assert.Equal("available", result.Status);
        Assert.Equal(sentence, context.Sentence);
        Assert.Equal(9, context.MatchStart);
        Assert.Equal(matchLength, context.MatchLength);
        Assert.Equal(HypothesisContextStatus.Available, persisted.ContextStatus);
        Assert.Equal(sentence, persisted.ContextSentence);
        Assert.Equal(9, persisted.ContextMatchStart);
        Assert.Equal(matchLength, persisted.ContextMatchLength);
        Assert.NotNull(persisted.ContextFetchedAtUtc);
        Assert.Equal(1, provider.CallCount);
    }

    [Fact]
    public async Task ResolveAsync_FailedSourceFetchReturnsRecoverableUnavailableContext()
    {
        await using var db = await CreateDbAsync();
        var fixture = await SeedPracticeAsync(db, "learner-b", "room-a", "resilience", "annotation-b");
        var provider = new StubSourcePageProvider(_ => new Dictionary<string, SourceSentenceResult>());
        var service = new VocabularyContextService(db, provider);

        var result = await service.ResolveAsync(fixture.SessionId, fixture.LearnerId, fixture.EntryId);

        var persisted = await db.HypothesisAnnotations.SingleAsync();
        Assert.Equal("unavailable", result.Status);
        Assert.Empty(result.Contexts);
        Assert.Equal(HypothesisContextStatus.Unavailable, persisted.ContextStatus);
        Assert.Null(persisted.ContextSentence);
        Assert.Null(persisted.ContextMatchStart);
        Assert.Null(persisted.ContextMatchLength);
        Assert.NotNull(persisted.ContextFetchedAtUtc);
        Assert.Equal(1, provider.CallCount);

        await service.ResolveAsync(fixture.SessionId, fixture.LearnerId, fixture.EntryId);
        Assert.Equal(1, provider.CallCount);

        persisted.ContextFetchedAtUtc = DateTimeOffset.UtcNow.AddMinutes(-16);
        await db.SaveChangesAsync();
        await service.ResolveAsync(fixture.SessionId, fixture.LearnerId, fixture.EntryId);
        Assert.Equal(2, provider.CallCount);
    }

    [Fact]
    public async Task ResolveAsync_ReusesSavedSelectorExcerptWithoutRetryingSourcePage()
    {
        await using var db = await CreateDbAsync();
        var fixture = await SeedPracticeAsync(db, "learner-excerpt", "room-a", "users", "annotation-excerpt");
        var annotation = await db.HypothesisAnnotations.SingleAsync();
        annotation.SelectorPrefix = "Scale from Zero to Millions of ";
        annotation.SelectorSuffix = " Introduction Scaling a system";
        await db.SaveChangesAsync();

        var provider = new StubSourcePageProvider(_ => new Dictionary<string, SourceSentenceResult>());
        var service = new VocabularyContextService(db, provider);

        var firstResult = await service.ResolveAsync(fixture.SessionId, fixture.LearnerId, fixture.EntryId);
        var firstExcerpt = Assert.Single(firstResult.Contexts);
        Assert.True(firstExcerpt.IsExcerpt);
        Assert.Equal("Scale from Zero to Millions of users Introduction Scaling a system", firstExcerpt.Sentence);
        Assert.Equal(1, provider.CallCount);

        annotation.ContextFetchedAtUtc = DateTimeOffset.UtcNow.AddYears(-1);
        await db.SaveChangesAsync();
        var repeatedResult = await service.ResolveAsync(fixture.SessionId, fixture.LearnerId, fixture.EntryId);

        var repeatedExcerpt = Assert.Single(repeatedResult.Contexts);
        Assert.True(repeatedExcerpt.IsExcerpt);
        Assert.Equal(firstExcerpt.Sentence, repeatedExcerpt.Sentence);
        Assert.Equal(1, provider.CallCount);
    }

    [Fact]
    public async Task ResolveAsync_ReturnsSavedContextWithoutSourceRequestAfterSevenDays()
    {
        await using var db = await CreateDbAsync();
        var fixture = await SeedPracticeAsync(db, "learner-c", "room-a", "resilience", "annotation-c");
        var sentence = "Building resilience takes time.";
        var matchLength = "resilience".Length;
        var annotation = await db.HypothesisAnnotations.SingleAsync();
        annotation.ContextStatus = HypothesisContextStatus.Available;
        annotation.ContextSentence = sentence;
        annotation.ContextMatchStart = 9;
        annotation.ContextMatchLength = matchLength;
        annotation.ContextFetchedAtUtc = DateTimeOffset.UtcNow.AddYears(-1);
        await db.SaveChangesAsync();

        var provider = new StubSourcePageProvider(_ => new Dictionary<string, SourceSentenceResult>());
        var service = new VocabularyContextService(db, provider);

        var result = await service.ResolveAsync(fixture.SessionId, fixture.LearnerId, fixture.EntryId);

        var context = Assert.Single(result.Contexts);
        Assert.Equal("available", result.Status);
        Assert.Equal(sentence, context.Sentence);
        Assert.Equal(9, context.MatchStart);
        Assert.Equal(matchLength, context.MatchLength);
        Assert.Equal(0, provider.CallCount);
    }

    [Fact]
    public async Task LoadSavedContextsAsync_ReturnsOnlyReusableContextForRequestedLearnerAndRoom()
    {
        await using var db = await CreateDbAsync();
        var learnerARoomA = await SeedPracticeAsync(db, "learner-a", "room-a", "resilience", "annotation-a-room-a");
        var learnerARoomB = await SeedPracticeAsync(db, "learner-a", "room-b", "resilience", "annotation-a-room-b");
        var learnerBRoomA = await SeedPracticeAsync(db, "learner-b", "room-a", "resilience", "annotation-b-room-a");

        var annotations = await db.HypothesisAnnotations.ToListAsync();
        SetSavedContext(annotations.Single(x => x.Id == "annotation-a-room-a"), "Learner A in room A uses resilience.");
        SetSavedContext(annotations.Single(x => x.Id == "annotation-a-room-b"), "Learner A in room B uses resilience.");
        SetSavedContext(annotations.Single(x => x.Id == "annotation-b-room-a"), "Learner B in room A uses resilience.");
        await db.SaveChangesAsync();

        var service = new VocabularyContextService(db, new StubSourcePageProvider(_ => new Dictionary<string, SourceSentenceResult>()));

        var cached = await service.LoadSavedContextsAsync(
            learnerARoomA.SessionId,
            learnerARoomA.LearnerId,
            [learnerARoomA.EntryId, learnerARoomB.EntryId, learnerBRoomA.EntryId, Guid.NewGuid()]);

        var entryCache = Assert.Single(cached);
        var context = Assert.Single(entryCache.Result.Contexts);
        Assert.Equal(learnerARoomA.EntryId, entryCache.VocabularyEntryId);
        Assert.Equal("annotation-a-room-a", context.AnnotationId);
        Assert.Equal("Learner A in room A uses resilience.", context.Sentence);

        Assert.Empty(await service.LoadSavedContextsAsync(Guid.NewGuid(), learnerARoomA.LearnerId, [learnerARoomA.EntryId]));
        Assert.Empty(await service.LoadSavedContextsAsync(learnerARoomB.SessionId, learnerARoomA.LearnerId, [learnerARoomB.EntryId]));
        Assert.Empty(await service.LoadSavedContextsAsync(learnerBRoomA.SessionId, learnerARoomA.LearnerId, [learnerBRoomA.EntryId]));

        var completedRoomSession = await db.PracticeSessions.SingleAsync(x => x.Id == learnerARoomB.SessionId);
        completedRoomSession.Status = SessionStatus.Completed;
        await db.SaveChangesAsync();
        Assert.Empty(await service.LoadSavedContextsAsync(learnerARoomB.SessionId, learnerARoomA.LearnerId, [learnerARoomB.EntryId]));
    }

    [Fact]
    public async Task ResolveAsync_IsolatesIdenticalVocabularyAcrossLearnersAndRooms()
    {
        await using var db = await CreateDbAsync();
        var learnerARoomA = await SeedPracticeAsync(db, "learner-a", "room-a", "resilience", "annotation-a-room-a");
        var learnerARoomB = await SeedPracticeAsync(db, "learner-a", "room-b", "resilience", "annotation-a-room-b");
        var learnerBRoomA = await SeedPracticeAsync(db, "learner-b", "room-a", "resilience", "annotation-b-room-a");

        var annotations = await db.HypothesisAnnotations.ToListAsync();
        SetSavedContext(annotations.Single(x => x.Id == "annotation-a-room-a"), "Learner A in room A uses resilience.");
        SetSavedContext(annotations.Single(x => x.Id == "annotation-a-room-b"), "Learner A in room B uses resilience.");
        SetSavedContext(annotations.Single(x => x.Id == "annotation-b-room-a"), "Learner B in room A uses resilience.");
        await db.SaveChangesAsync();

        var provider = new StubSourcePageProvider(_ => new Dictionary<string, SourceSentenceResult>());
        var service = new VocabularyContextService(db, provider);

        var learnerAResult = await service.ResolveAsync(learnerARoomA.SessionId, learnerARoomA.LearnerId, learnerARoomA.EntryId);
        var learnerBResult = await service.ResolveAsync(learnerBRoomA.SessionId, learnerBRoomA.LearnerId, learnerBRoomA.EntryId);

        var learnerAContext = Assert.Single(learnerAResult.Contexts);
        var learnerBContext = Assert.Single(learnerBResult.Contexts);
        Assert.Equal("annotation-a-room-a", learnerAContext.AnnotationId);
        Assert.Equal("Learner A in room A uses resilience.", learnerAContext.Sentence);
        Assert.Equal("annotation-b-room-a", learnerBContext.AnnotationId);
        Assert.Equal("Learner B in room A uses resilience.", learnerBContext.Sentence);
        Assert.DoesNotContain(learnerAResult.Contexts, x => x.AnnotationId == "annotation-a-room-b");
        Assert.Equal(0, provider.CallCount);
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

    private static void SetSavedContext(HypothesisAnnotation annotation, string sentence)
    {
        annotation.ContextStatus = HypothesisContextStatus.Available;
        annotation.ContextSentence = sentence;
        annotation.ContextMatchStart = sentence.IndexOf("resilience", StringComparison.Ordinal);
        annotation.ContextMatchLength = "resilience".Length;
        annotation.ContextFetchedAtUtc = DateTimeOffset.UtcNow.AddYears(-1);
    }

    private static async Task<PracticeFixture> SeedPracticeAsync(
        TypingNekoDbContext db,
        string learnerKey,
        string groupId,
        string text,
        string annotationId)
    {
        var learnerId = Guid.NewGuid();
        var entry = new VocabularyEntry
        {
            LearnerId = learnerId,
            GroupId = groupId,
            DisplayText = text,
            NormalizedText = TypingRules.Normalize(text),
            IsActive = true
        };
        var session = new PracticeSession
        {
            LearnerId = learnerId,
            GroupId = groupId,
            Status = SessionStatus.Active
        };
        db.VocabularyEntries.Add(entry);
        db.PracticeSessions.Add(session);
        db.PracticeAttempts.Add(new PracticeAttempt
        {
            SessionId = session.Id,
            VocabularyEntryId = entry.Id,
            DisplayTextSnapshot = text,
            TypedText = text,
            Completed = true,
            Status = AttemptStatus.Completed
        });
        db.HypothesisAnnotations.Add(new HypothesisAnnotation
        {
            Id = annotationId,
            LearnerId = learnerId,
            GroupId = groupId,
            Uri = $"https://example.test/{learnerKey}",
            HighlightText = text,
            ContextStatus = HypothesisContextStatus.NotRequested
        });
        await db.SaveChangesAsync();
        return new PracticeFixture(learnerId, session.Id, entry.Id);
    }

    private sealed record PracticeFixture(Guid LearnerId, Guid SessionId, Guid EntryId);

    private sealed class StubSourcePageProvider(
        Func<IReadOnlyCollection<SourceQuoteRequest>, IReadOnlyDictionary<string, SourceSentenceResult>> resolve) : ISourcePageProvider
    {
        public int CallCount { get; private set; }

        public Task<SourceSentenceResult> ResolveSentenceAsync(
            Uri sourceUri,
            string exact,
            string? prefix,
            string? suffix,
            CancellationToken cancellationToken = default)
            => Task.FromResult(SourceSentenceResult.Unavailable);

        public Task<IReadOnlyDictionary<string, SourceSentenceResult>> ResolveSentencesAsync(
            IReadOnlyCollection<SourceQuoteRequest> requests,
            CancellationToken cancellationToken = default)
        {
            CallCount++;
            return Task.FromResult(resolve(requests));
        }
    }
}
