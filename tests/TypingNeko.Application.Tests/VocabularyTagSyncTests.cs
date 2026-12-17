using System.Net;
using System.Text;
using Microsoft.EntityFrameworkCore;
using TypingNeko.Application.Services;
using TypingNeko.Domain.Entities;
using TypingNeko.Domain.Services;
using TypingNeko.Infrastructure.Hypothesis;
using TypingNeko.Infrastructure.Persistence;

namespace TypingNeko.Application.Tests;

public sealed class VocabularyTagSyncTests
{
    [Fact]
    public async Task SyncRoom_MatchesCustomTagsCaseInsensitivelyAndDeduplicatesAnnotationIds()
    {
        await using var db = await CreateDbAsync();
        var learnerId = Guid.NewGuid();
        db.Learners.Add(new Learner { Id = learnerId, GoogleSubject = "subject-a", VocabularyTagsJson = "[\"reading\",\"review\"]" });
        db.HypothesisRooms.Add(new HypothesisRoom { LearnerId = learnerId, GroupId = "room-a", Name = "Room A", IsMember = true });
        await db.SaveChangesAsync();
        var handler = new StubHandler(request =>
        {
            var path = request.RequestUri!.AbsolutePath;
            if (path.EndsWith("/profile", StringComparison.Ordinal)) return Json("{\"userid\":\"acct:a\"}");
            if (path.EndsWith("/profile/groups", StringComparison.Ordinal)) return Json("[{\"id\":\"room-a\",\"name\":\"Room A\"}]");
            Assert.Contains("group=room-a", request.RequestUri.Query, StringComparison.Ordinal);
            Assert.DoesNotContain("tag=", request.RequestUri.Query, StringComparison.OrdinalIgnoreCase);
            return Json("""
                {"rows":[
                  {"id":"annotation-1","uri":"https://example.test/1","tags":["READING","review"],"target":[{"selector":[{"exact":"resilience"}]}]},
                  {"id":"annotation-1","uri":"https://example.test/1","tags":["READING","review"],"target":[{"selector":[{"exact":"resilience"}]}]},
                  {"id":"annotation-2","uri":"https://example.test/2","tags":["other"],"target":[{"selector":[{"exact":"irrelevant"}]}]}
                ]}
                """);
        });
        var service = CreateService(db, handler);

        var result = await service.SyncRoomAsync(learnerId, "valid-token", "room-a", vocabularyTags: ["reading", "review"]);

        Assert.Equal("success", result.Status);
        Assert.Equal(1, result.ImportedCount);
        Assert.Single(await db.VocabularyEntries.Where(x => x.LearnerId == learnerId && x.IsActive).ToListAsync());
        Assert.Equal("resilience", (await db.VocabularyEntries.SingleAsync()).DisplayText);
    }

    [Fact]
    public async Task SyncRoom_IncompleteSecondPagePreservesLastSuccessfulVocabulary()
    {
        await using var db = await CreateDbAsync();
        var learnerId = Guid.NewGuid();
        db.Learners.Add(new Learner { Id = learnerId, GoogleSubject = "subject-a", VocabularyTagsJson = "[\"reading\"]" });
        db.HypothesisRooms.Add(new HypothesisRoom
        {
            LearnerId = learnerId,
            GroupId = "room-a",
            Name = "Room A",
            IsMember = true,
            LastSuccessfulSyncUtc = DateTimeOffset.UtcNow.AddDays(-1)
        });
        db.VocabularyEntries.Add(new VocabularyEntry
        {
            LearnerId = learnerId,
            GroupId = "room-a",
            DisplayText = "old word",
            NormalizedText = TypingRules.Normalize("old word"),
            IsActive = true
        });
        await db.SaveChangesAsync();
        var handler = new StubHandler(request =>
        {
            var path = request.RequestUri!.AbsolutePath;
            if (path.EndsWith("/profile", StringComparison.Ordinal)) return Json("{\"userid\":\"acct:a\"}");
            if (path.EndsWith("/profile/groups", StringComparison.Ordinal)) return Json("[{\"id\":\"room-a\",\"name\":\"Room A\"}]");
            if (request.RequestUri.Query.Contains("offset=0", StringComparison.Ordinal))
            {
                var rows = string.Join(',', Enumerable.Range(0, 200).Select(index => $"{{\"id\":\"ann-{index}\",\"tags\":[\"reading\"],\"target\":[{{\"selector\":[{{\"exact\":\"word-{index}\"}}]}}]}}"));
                return Json($"{{\"rows\":[{rows}]}}");
            }
            return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
        });
        var service = CreateService(db, handler);

        var result = await service.SyncRoomAsync(learnerId, "valid-token", "room-a", vocabularyTags: ["reading"]);

        Assert.Equal("failed", result.Status);
        var oldEntry = await db.VocabularyEntries.SingleAsync();
        Assert.True(oldEntry.IsActive);
        Assert.Equal("old word", oldEntry.DisplayText);
    }

    [Fact]
    public async Task EmptyConfiguredTagList_ReconcilesOnlySelectedRoomAfterCompleteSearch()
    {
        await using var db = await CreateDbAsync();
        var learnerId = Guid.NewGuid();
        db.Learners.Add(new Learner { Id = learnerId, GoogleSubject = "subject-a", VocabularyTagsJson = "[]" });
        db.HypothesisRooms.AddRange(
            new HypothesisRoom { LearnerId = learnerId, GroupId = "room-a", Name = "Room A", IsMember = true },
            new HypothesisRoom { LearnerId = learnerId, GroupId = "room-b", Name = "Room B", IsMember = true });
        db.VocabularyEntries.AddRange(
            new VocabularyEntry { LearnerId = learnerId, GroupId = "room-a", DisplayText = "old a", NormalizedText = "old a", IsActive = true },
            new VocabularyEntry { LearnerId = learnerId, GroupId = "room-b", DisplayText = "keep b", NormalizedText = "keep b", IsActive = true });
        await db.SaveChangesAsync();
        var handler = new StubHandler(request =>
        {
            var path = request.RequestUri!.AbsolutePath;
            if (path.EndsWith("/profile", StringComparison.Ordinal)) return Json("{\"userid\":\"acct:a\"}");
            if (path.EndsWith("/profile/groups", StringComparison.Ordinal)) return Json("[{\"id\":\"room-a\",\"name\":\"Room A\"},{\"id\":\"room-b\",\"name\":\"Room B\"}]");
            return Json("{\"rows\":[]}");
        });
        var service = CreateService(db, handler);

        var result = await service.SyncRoomAsync(learnerId, "valid-token", "room-a", vocabularyTags: []);

        Assert.Equal("empty", result.Status);
        Assert.False((await db.VocabularyEntries.SingleAsync(x => x.GroupId == "room-a")).IsActive);
        Assert.True((await db.VocabularyEntries.SingleAsync(x => x.GroupId == "room-b")).IsActive);
    }

    private static async Task<TypingNekoDbContext> CreateDbAsync()
    {
        var options = new DbContextOptionsBuilder<TypingNekoDbContext>().UseSqlite("Data Source=:memory:").Options;
        var db = new TypingNekoDbContext(options);
        await db.Database.OpenConnectionAsync();
        await db.Database.EnsureCreatedAsync();
        return db;
    }

    private static HypothesisSyncService CreateService(TypingNekoDbContext db, HttpMessageHandler handler)
        => new(db, new HypothesisApiClient(new HttpClient(handler) { BaseAddress = new Uri("https://hypothes.is/api/") }));

    private static HttpResponseMessage Json(string body)
        => new(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(respond(request));
    }
}
