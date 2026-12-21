using System.Net;
using System.Text;
using Bunit;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TypingNeko.App.Authentication;
using TypingNeko.App.Components.Pages;
using TypingNeko.Application.Services;
using TypingNeko.Domain.Entities;
using TypingNeko.Infrastructure.Hypothesis;
using TypingNeko.Infrastructure.Persistence;

namespace TypingNeko.App.Tests;

public sealed class DailyPracticeRoomSelectionTests
{
    [Fact]
    public async Task DailyPractice_ShowsAvailableRoomsWithRoomScopedDestinations()
    {
        using var context = new BunitContext();
        await using var db = await ConfigureServicesAsync(context, ["room-a", "room-b"]);

        var cut = context.Render<DailyPractice>();

        var roomCards = cut.FindAll("a.daily-room-card");
        Assert.Equal(2, roomCards.Count);
        Assert.Contains("Room room-a", roomCards[0].TextContent, StringComparison.Ordinal);
        Assert.Equal("/daily?groupId=room-a", roomCards[0].GetAttribute("href"));
        Assert.Contains("Room room-b", roomCards[1].TextContent, StringComparison.Ordinal);
        Assert.Equal("/daily?groupId=room-b", roomCards[1].GetAttribute("href"));
    }

    [Fact]
    public async Task DailyPractice_ShowsEmptyStateWhenNoRoomsAreAvailable()
    {
        using var context = new BunitContext();
        await using var db = await ConfigureServicesAsync(context, []);

        var cut = context.Render<DailyPractice>();

        Assert.Contains("No rooms available", cut.Markup, StringComparison.Ordinal);
        Assert.Contains("Connect or sync a Hypothesis room", cut.Markup, StringComparison.Ordinal);
        Assert.Empty(cut.FindAll("a.daily-room-card"));
    }

    [Fact]
    public async Task DailyPractice_ChoosingRoomWithSectionTodayStartsItsSessionImmediately()
    {
        using var context = new BunitContext();
        await using var db = await ConfigureServicesAsync(context, ["room-a"], includeSectionToday: true);

        var cut = context.Render<DailyPractice>();
        await cut.Find("a.daily-room-card").ClickAsync();

        var navigation = context.Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>();
        Assert.StartsWith("/typing?groupId=room-a&dailySessionId=", new Uri(navigation.Uri).PathAndQuery, StringComparison.Ordinal);
        Assert.Contains("dailyTimeZone=UTC", navigation.Uri, StringComparison.Ordinal);
        var session = Assert.Single(db.PracticeSessions);
        Assert.Equal("room-a", session.GroupId);
        Assert.NotNull(session.DailyPracticeAssignmentId);
    }

    [Fact]
    public async Task DailyPractice_ChoosingRoomWithoutSectionTodayOpensScheduleWithTodaySelected()
    {
        using var context = new BunitContext();
        await using var db = await ConfigureServicesAsync(context, ["room-empty"]);

        var cut = context.Render<DailyPractice>();
        await cut.Find("a.daily-room-card").ClickAsync();

        var navigation = context.Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var todayWeekStart = DailyPracticeCalendar.MondayOf(today);
        var uri = new Uri(navigation.Uri);
        Assert.Equal("/daily", uri.AbsolutePath);
        Assert.Contains("groupId=room-empty", uri.Query, StringComparison.Ordinal);
        Assert.Contains($"weekStart={todayWeekStart:yyyy-MM-dd}", uri.Query, StringComparison.Ordinal);
        Assert.Contains($"date={today:yyyy-MM-dd}", uri.Query, StringComparison.Ordinal);
        Assert.Empty(await db.PracticeSessions.ToListAsync());
    }

    private static async Task<TypingNekoDbContext> ConfigureServicesAsync(BunitContext context, string[] groupIds, bool includeSectionToday = false)
    {
        var options = new DbContextOptionsBuilder<TypingNekoDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;
        var db = new TypingNekoDbContext(options);
        await db.Database.OpenConnectionAsync();
        await db.Database.EnsureCreatedAsync();

        var learnerId = Guid.NewGuid();
        db.Learners.Add(new Learner { Id = learnerId, GoogleSubject = "daily-room-test" });
        if (includeSectionToday)
        {
            db.HypothesisAnnotations.Add(new HypothesisAnnotation
            {
                Id = "annotation-today",
                LearnerId = learnerId,
                GroupId = groupIds[0],
                Uri = "https://example.test/article",
                HighlightText = "practice",
                TagsJson = "[\"vocab\"]",
                CreatedAtUtc = DateTimeOffset.UtcNow,
                UpdatedAtUtc = DateTimeOffset.UtcNow
            });
        }
        await db.SaveChangesAsync();

        context.Services.AddAuthorizationCore();
        context.Services.AddScoped<AuthenticationStateProvider>(_ => new FakeAuthenticationStateProvider(learnerId));
        context.Services.AddScoped<CurrentWorkspaceAccessor>();
        context.Services.AddScoped(_ => db);

        var handler = new RoomListHandler(groupIds);
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://hypothes.is/api/") };
        var api = new HypothesisApiClient(http);
        var dataProtection = new EphemeralDataProtectionProvider();
        context.Services.AddSingleton<IDataProtectionProvider>(dataProtection);
        context.Services.AddScoped(_ => api);
        context.Services.AddScoped<HypothesisAccountService>();
        context.Services.AddScoped<VocabularyTagService>();
        context.Services.AddScoped<HypothesisSyncService>();
        context.Services.AddSingleton(TimeProvider.System);
        context.Services.AddScoped<DailyPracticeCalendar>();
        context.Services.AddScoped<DailyPracticeService>();
        await new HypothesisAccountService(db, api, dataProtection).ConnectAsync(learnerId, "test-token");

        var jsModule = context.JSInterop.SetupModule("./Components/Pages/DailyPractice.razor.js");
        jsModule.Setup<string>("getTimeZoneId").SetResult("UTC");

        return db;
    }

    private sealed class RoomListHandler(string[] groupIds) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var path = request.RequestUri!.AbsolutePath;
            var body = path.EndsWith("/profile/groups", StringComparison.Ordinal)
                ? System.Text.Json.JsonSerializer.Serialize(groupIds.Select(groupId => new { id = groupId, name = $"Room {groupId}" }))
                : path.EndsWith("/profile", StringComparison.Ordinal)
                    ? "{\"userid\":\"acct:test@example.org\"}"
                    : "{\"rows\":[]}";
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            });
        }
    }
}
