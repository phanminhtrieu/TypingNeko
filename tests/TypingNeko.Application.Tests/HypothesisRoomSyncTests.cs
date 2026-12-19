using System.Net;
using System.Text;
using Microsoft.EntityFrameworkCore;
using TypingNeko.Application.Services;
using TypingNeko.Domain.Entities;
using TypingNeko.Domain.Services;
using TypingNeko.Infrastructure.Hypothesis;
using TypingNeko.Infrastructure.Persistence;
using Xunit;

namespace TypingNeko.Application.Tests;

public sealed class HypothesisRoomSyncTests
{
    private static readonly Guid LearnerId = Guid.NewGuid();

    [Fact]
    public async Task GetRooms_DistinguishesEmptyMembershipFromUnauthenticatedProfile()
    {
        await using var db = await CreateDbAsync();
        var unauthenticatedHandler = new StubHandler(request =>
            request.RequestUri!.AbsolutePath.EndsWith("/profile", StringComparison.Ordinal)
                ? Json(HttpStatusCode.OK, "{\"userid\":null}")
                : Json(HttpStatusCode.OK, "[]"));
        var service = CreateService(db, unauthenticatedHandler);

        var unauthenticated = await service.GetRoomsAsync(LearnerId, "bad-token");

        Assert.False(unauthenticated.IsAvailable);
        Assert.False(unauthenticated.IsAuthenticated);
        Assert.Contains("token", unauthenticated.Message, StringComparison.OrdinalIgnoreCase);

        var emptyHandler = new StubHandler(request =>
            request.RequestUri!.AbsolutePath.EndsWith("/profile", StringComparison.Ordinal)
                ? Json(HttpStatusCode.OK, "{\"userid\":\"acct:learner@example.org\"}")
                : Json(HttpStatusCode.OK, "[]"));
        service = CreateService(db, emptyHandler);

        var empty = await service.GetRoomsAsync(LearnerId, "valid-token");

        Assert.True(empty.IsAvailable);
        Assert.True(empty.IsAuthenticated);
        Assert.Empty(empty.Rooms);
    }

    [Fact]
    public async Task SyncRoom_OnlyReconcilesSelectedRoomAndDeduplicatesWithinIt()
    {
        await using var db = await CreateDbAsync();
        db.Learners.Add(new Learner { Id = LearnerId, DisplayName = "Learner" });
        db.HypothesisRooms.AddRange(
            new HypothesisRoom { LearnerId = LearnerId, GroupId = "room-a", Name = "Room A", IsMember = true },
            new HypothesisRoom { LearnerId = LearnerId, GroupId = "room-b", Name = "Room B", IsMember = true });
        db.VocabularyEntries.AddRange(
            NewEntry("room-a", "stale word"),
            NewEntry("room-b", "resilience"));
        await db.SaveChangesAsync();

        var handler = new StubHandler(request =>
        {
            var path = request.RequestUri!.AbsolutePath;
            if (path.EndsWith("/profile", StringComparison.Ordinal))
                return Json(HttpStatusCode.OK, "{\"userid\":\"acct:learner@example.org\"}");
            if (path.EndsWith("/profile/groups", StringComparison.Ordinal))
                return Json(HttpStatusCode.OK, "[{\"id\":\"room-a\",\"name\":\"Room A\",\"type\":\"private\"},{\"id\":\"room-b\",\"name\":\"Room B\",\"type\":\"private\"}]");
            Assert.Contains("group=room-a", request.RequestUri.Query, StringComparison.Ordinal);
            return Json(HttpStatusCode.OK, "{\"rows\":[{\"id\":\"annotation-a\",\"uri\":\"https://example.org\",\"tags\":[\"vocab\"],\"created\":\"2026-12-13T09:44:35Z\",\"updated\":\"2026-12-13T09:44:35Z\",\"target\":[{\"selector\":[{\"type\":\"TextQuoteSelector\",\"exact\":\"resilience\"}]}]}]}");
        });
        var service = CreateService(db, handler);

        var firstSync = await service.SyncRoomAsync(LearnerId, "valid-token", "room-a");

        Assert.Equal("success", firstSync.Status);
        Assert.Equal(1, firstSync.CreatedCount);
        Assert.Equal(1, firstSync.RemovedCount);
        Assert.False((await db.VocabularyEntries.SingleAsync(x => x.GroupId == "room-a" && x.DisplayText == "stale word")).IsActive);
        Assert.True((await db.VocabularyEntries.SingleAsync(x => x.GroupId == "room-b")).IsActive);
        Assert.Equal("None", (await db.HypothesisRooms.SingleAsync(x => x.GroupId == "room-b")).LastSyncStatus.ToString());

        var repeatedSync = await service.SyncRoomAsync(LearnerId, "valid-token", "room-a");

        Assert.Equal("success", repeatedSync.Status);
        Assert.Equal(0, repeatedSync.CreatedCount);
        Assert.Equal(1, repeatedSync.DeduplicatedCount);
        Assert.Equal(1, await db.VocabularyEntries.CountAsync(x => x.GroupId == "room-a" && x.NormalizedText == TypingRules.Normalize("resilience")));
    }

    [Fact]
    public async Task FailedSync_PreservesSelectedRoomsLastSuccessfulWords()
    {
        await using var db = await CreateDbAsync();
        var lastSuccessfulSync = DateTimeOffset.UtcNow.AddDays(-1);
        db.Learners.Add(new Learner { Id = LearnerId, DisplayName = "Learner" });
        db.HypothesisRooms.Add(new HypothesisRoom
        {
            LearnerId = LearnerId,
            GroupId = "room-a",
            Name = "Room A",
            IsMember = true,
            LastSuccessfulSyncUtc = lastSuccessfulSync
        });
        db.VocabularyEntries.Add(NewEntry("room-a", "resilience"));
        await db.SaveChangesAsync();

        var handler = new StubHandler(request =>
        {
            var path = request.RequestUri!.AbsolutePath;
            if (path.EndsWith("/profile", StringComparison.Ordinal))
                return Json(HttpStatusCode.OK, "{\"userid\":\"acct:learner@example.org\"}");
            if (path.EndsWith("/profile/groups", StringComparison.Ordinal))
                return Json(HttpStatusCode.OK, "[{\"id\":\"room-a\",\"name\":\"Room A\"}]");
            return Json(HttpStatusCode.ServiceUnavailable, "{}");
        });
        var service = CreateService(db, handler);

        var result = await service.SyncRoomAsync(LearnerId, "valid-token", "room-a");

        Assert.Equal("failed", result.Status);
        Assert.True((await db.VocabularyEntries.SingleAsync()).IsActive);
        var room = await db.HypothesisRooms.SingleAsync();
        Assert.Equal("Failed", room.LastSyncStatus.ToString());
        Assert.Equal(lastSuccessfulSync, room.LastSuccessfulSyncUtc);
    }

    [Fact]
    public async Task AuthenticationFailure_DoesNotClearLastKnownMembership()
    {
        await using var db = await CreateDbAsync();
        db.Learners.Add(new Learner { Id = LearnerId, DisplayName = "Learner" });
        db.HypothesisRooms.Add(new HypothesisRoom { LearnerId = LearnerId, GroupId = "room-a", Name = "Room A", IsMember = true });
        db.VocabularyEntries.Add(NewEntry("room-a", "resilience"));
        await db.SaveChangesAsync();
        var handler = new StubHandler(_ => Json(HttpStatusCode.OK, "{\"userid\":null}"));
        var service = CreateService(db, handler);

        var result = await service.SyncRoomAsync(LearnerId, "invalid-token", "room-a");

        Assert.Equal("failed", result.Status);
        var room = await db.HypothesisRooms.SingleAsync();
        Assert.True(room.IsMember);
        Assert.Equal("Failed", room.LastSyncStatus.ToString());
        Assert.True((await db.VocabularyEntries.SingleAsync()).IsActive);
    }

    [Fact]
    public async Task EmptySync_ReconcilesOnlyTheSelectedRoom()
    {
        await using var db = await CreateDbAsync();
        db.Learners.Add(new Learner { Id = LearnerId, DisplayName = "Learner" });
        db.HypothesisRooms.AddRange(
            new HypothesisRoom { LearnerId = LearnerId, GroupId = "room-a", Name = "Room A", IsMember = true },
            new HypothesisRoom { LearnerId = LearnerId, GroupId = "room-b", Name = "Room B", IsMember = true });
        db.VocabularyEntries.AddRange(NewEntry("room-a", "old room a word"), NewEntry("room-b", "room b word"));
        await db.SaveChangesAsync();
        var handler = new StubHandler(request =>
        {
            var path = request.RequestUri!.AbsolutePath;
            if (path.EndsWith("/profile", StringComparison.Ordinal))
                return Json(HttpStatusCode.OK, "{\"userid\":\"acct:learner@example.org\"}");
            if (path.EndsWith("/profile/groups", StringComparison.Ordinal))
                return Json(HttpStatusCode.OK, "[{\"id\":\"room-a\",\"name\":\"Room A\"},{\"id\":\"room-b\",\"name\":\"Room B\"}]");
            Assert.Contains("group=room-a", request.RequestUri.Query, StringComparison.Ordinal);
            return Json(HttpStatusCode.OK, "{\"rows\":[]}");
        });
        var service = CreateService(db, handler);

        var result = await service.SyncRoomAsync(LearnerId, "valid-token", "room-a");

        Assert.Equal("empty", result.Status);
        Assert.Equal(1, result.RemovedCount);
        Assert.False((await db.VocabularyEntries.SingleAsync(x => x.GroupId == "room-a")).IsActive);
        Assert.True((await db.VocabularyEntries.SingleAsync(x => x.GroupId == "room-b")).IsActive);
        Assert.Equal("Empty", (await db.HypothesisRooms.SingleAsync(x => x.GroupId == "room-a")).LastSyncStatus.ToString());
        Assert.Equal("None", (await db.HypothesisRooms.SingleAsync(x => x.GroupId == "room-b")).LastSyncStatus.ToString());
    }

    private static VocabularyEntry NewEntry(string groupId, string text) => new()
    {
        LearnerId = LearnerId,
        GroupId = groupId,
        DisplayText = text,
        NormalizedText = TypingRules.Normalize(text),
        IsActive = true
    };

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

    private static HypothesisSyncService CreateService(TypingNekoDbContext db, HttpMessageHandler handler)
    {
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://hypothes.is/api/") };
        return new HypothesisSyncService(db, new HypothesisApiClient(http));
    }

    private static HttpResponseMessage Json(HttpStatusCode status, string body)
        => new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(respond(request));
    }
}
