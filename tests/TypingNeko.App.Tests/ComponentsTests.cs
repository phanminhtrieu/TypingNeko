using System.Net;
using System.Text;
using Bunit;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TypingNeko.App.Authentication;
using TypingNeko.App.Components.Pages;
using TypingNeko.App.Services;
using TypingNeko.Application.Contracts;
using TypingNeko.Application.Services;
using TypingNeko.Infrastructure.Hypothesis;
using TypingNeko.Infrastructure.Persistence;
using Xunit;

namespace TypingNeko.App.Tests;

public sealed class ComponentsTests
{
    [Fact]
    public void AppProject_IsAvailableForComponentRendering()
    {
        Assert.NotNull(typeof(TypingNeko.App.Components.App));
    }

    [Fact]
    public void WordTrace_ShowsOrderedWordsAndInitialProgressAccessibly()
    {
        using var context = new BunitContext();
        var words = new[]
        {
            new VocabularyDto(Guid.NewGuid(), "cure", true, null, null, true),
            new VocabularyDto(Guid.NewGuid(), "apple", true, null, null, true),
            new VocabularyDto(Guid.NewGuid(), "pencil", true, null, null, true)
        };

        var cut = context.Render<WordTrace>(parameters => parameters
            .Add(component => component.Words, words)
            .Add(component => component.CurrentIndex, 0)
            .Add(component => component.SessionId, Guid.NewGuid()));

        Assert.Equal(new[] { "cure", "apple", "pencil" },
            cut.FindAll("[data-trace-index]").Select(row => row.QuerySelector("[data-role='trace-word']")!.TextContent).ToArray());
        Assert.Equal("current", cut.Find("[data-trace-index='0']").GetAttribute("data-status"));
        Assert.Equal("step", cut.Find("[data-trace-index='0']").GetAttribute("aria-current"));
        Assert.Equal("upcoming", cut.Find("[data-trace-index='1']").GetAttribute("data-status"));
        Assert.Equal("0", cut.Find("[data-role='word-trace']").GetAttribute("tabindex"));
        Assert.Equal("Session word trace", cut.Find("[data-role='word-trace']").GetAttribute("aria-label"));
        Assert.Empty(cut.FindAll("[data-role='trace-retry']"));
    }

    [Fact]
    public void WordTrace_ShowsAllWordsCompletedAndLastSubmissionOnResult()
    {
        using var context = new BunitContext();
        var words = new[]
        {
            new VocabularyDto(Guid.NewGuid(), "cure", true, null, null, true),
            new VocabularyDto(Guid.NewGuid(), "apple", true, null, null, true)
        };

        var cut = context.Render<WordTrace>(parameters => parameters
            .Add(component => component.Words, words)
            .Add(component => component.CurrentIndex, null)
            .Add(component => component.LastSubmittedIndex, 1)
            .Add(component => component.IsComplete, true)
            .Add(component => component.SessionId, Guid.NewGuid()));

        Assert.All(cut.FindAll("[data-trace-index]"), row => Assert.Equal("completed", row.GetAttribute("data-status")));
        Assert.Null(cut.Find("[data-trace-index='1']").GetAttribute("aria-current"));
        Assert.Equal("true", cut.Find("[data-trace-index='1']").GetAttribute("data-most-recent"));
        Assert.Empty(cut.FindAll(".word-trace-status"));
        Assert.Empty(cut.FindAll("[data-role='trace-retry']"));
    }

    [Fact]
    public void WordTrace_KeepsSubmittedWordCurrentDuringContextPause()
    {
        using var context = new BunitContext();
        var words = new[]
        {
            new VocabularyDto(Guid.NewGuid(), "cure", true, null, null, true),
            new VocabularyDto(Guid.NewGuid(), "apple", true, null, null, true)
        };

        var cut = context.Render<WordTrace>(parameters => parameters
            .Add(component => component.Words, words)
            .Add(component => component.CurrentIndex, 0)
            .Add(component => component.SubmittedIndexes, new[] { 0 })
            .Add(component => component.LastSubmittedIndex, 0)
            .Add(component => component.AllowRetry, false)
            .Add(component => component.SessionId, Guid.NewGuid()));

        var submittedRow = cut.Find("[data-trace-index='0']");
        Assert.Equal("current", submittedRow.GetAttribute("data-status"));
        Assert.Equal("step", submittedRow.GetAttribute("aria-current"));
        Assert.Equal("true", submittedRow.GetAttribute("data-most-recent"));
        Assert.Empty(cut.FindAll(".word-trace-status"));
        Assert.Empty(cut.FindAll("[data-role='trace-retry']"));
        Assert.Equal("upcoming", cut.Find("[data-trace-index='1']").GetAttribute("data-status"));
    }

    [Fact]
    public void WordTrace_ShowsRetryControlsForEverySubmittedWord()
    {
        using var context = new BunitContext();
        var words = new[]
        {
            new VocabularyDto(Guid.NewGuid(), "cure", true, null, null, true),
            new VocabularyDto(Guid.NewGuid(), "apple", true, null, null, true),
            new VocabularyDto(Guid.NewGuid(), "pencil", true, null, null, true)
        };

        var cut = context.Render<WordTrace>(parameters => parameters
            .Add(component => component.Words, words)
            .Add(component => component.CurrentIndex, 2)
            .Add(component => component.SubmittedIndexes, new[] { 0, 1 })
            .Add(component => component.LastSubmittedIndex, 1)
            .Add(component => component.SessionId, Guid.NewGuid()));

        var retryButtons = cut.FindAll("[data-role='trace-retry']");
        Assert.Equal(2, retryButtons.Count);
        Assert.Equal("Retry cure", retryButtons[0].GetAttribute("aria-label"));
        Assert.Equal("cure", retryButtons[0].TextContent);
        Assert.Equal("Retry apple", retryButtons[1].GetAttribute("aria-label"));
        Assert.Equal("apple", retryButtons[1].TextContent);
        Assert.Empty(cut.FindAll("[data-trace-index='2'][data-status='upcoming'] [data-role='trace-retry']"));
    }

    [Fact]
    public async Task Dashboard_ShowsSeparateRoomSyncActionsWithoutBulkSync()
    {
        var options = new DbContextOptionsBuilder<TypingNekoDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;
        await using var db = new TypingNekoDbContext(options);
        await db.Database.OpenConnectionAsync();
        await db.Database.EnsureCreatedAsync();

        using var context = new BunitContext();
        var learnerId = Guid.NewGuid();
        db.Learners.Add(new TypingNeko.Domain.Entities.Learner { Id = learnerId, GoogleSubject = "test-subject" });
        await db.SaveChangesAsync();
        context.Services.AddAuthorizationCore();
        context.Services.AddScoped<AuthenticationStateProvider>(_ => new FakeAuthenticationStateProvider(learnerId));
        context.Services.AddScoped<CurrentWorkspaceAccessor>();
        context.Services.AddScoped(_ => db);
        var http = new HttpClient(new RoomListHandler()) { BaseAddress = new Uri("https://hypothes.is/api/") };
        var api = new HypothesisApiClient(http);
        var dataProtection = new EphemeralDataProtectionProvider();
        context.Services.AddSingleton<IDataProtectionProvider>(dataProtection);
        context.Services.AddScoped(_ => api);
        context.Services.AddScoped<HypothesisAccountService>();
        context.Services.AddScoped<VocabularyTagService>();
        context.Services.AddScoped<HypothesisSyncService>();
        context.Services.AddMemoryCache();
        context.Services.AddScoped<RoomListCacheService>();
        await new HypothesisAccountService(db, api, dataProtection).ConnectAsync(learnerId, "test-token");

        var cut = context.Render<Home>();

        var dailyStartLink = cut.Find("a.daily-start-link");
        Assert.Equal("/daily", dailyStartLink.GetAttribute("href"));
        Assert.Equal("Start daily practice", dailyStartLink.GetAttribute("aria-label"));
        Assert.EndsWith("images/start-no-background.svg", dailyStartLink.QuerySelector("img")!.GetAttribute("src"), StringComparison.Ordinal);
        Assert.Equal("Start daily practice", dailyStartLink.QuerySelector("img")!.GetAttribute("alt"));
        Assert.Empty(cut.FindAll(".hero-panel"));
        Assert.Contains(cut.FindAll("button"), button => button.TextContent.Contains("Refresh rooms", StringComparison.Ordinal));
        Assert.Contains("Room A", cut.Markup, StringComparison.Ordinal);
        Assert.Contains("Room B", cut.Markup, StringComparison.Ordinal);
        Assert.Equal(2, cut.FindAll("article.room-card").Count);
        Assert.Equal(2, cut.FindAll("button").Count(button => button.TextContent.Contains("Sync this room", StringComparison.Ordinal)));
        Assert.Equal(2, cut.FindAll("article.room-card a").Count(link => link.TextContent.Contains("Daily practice", StringComparison.Ordinal)));
        Assert.Equal(2, cut.FindAll("article.room-card a").Count(link => link.TextContent.Trim() == "Practice"));
        Assert.DoesNotContain("Sync all", cut.Markup, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Sync from Hypothesis", cut.Markup, StringComparison.OrdinalIgnoreCase);

        await cut.Find("article.room-card button.primary-button").ClickAsync();
        Assert.Contains("No highlights with your configured tags", cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void RetryDecision_RendersAccessibleChoicesAndSeparateConfirmActions()
    {
        using var context = new BunitContext();
        var cut = context.Render<RetryDecision>();

        var decision = cut.Find("[data-role='retry-decision']");
        Assert.NotNull(decision.GetAttribute("hidden"));
        Assert.Equal("Did you understand this word?", decision.GetAttribute("aria-label"));
        Assert.Equal("dialog", decision.GetAttribute("role"));
        Assert.Equal("true", decision.GetAttribute("aria-modal"));
        Assert.Equal(new[] { "retry", "not-retry" },
            cut.FindAll("[data-role='retry-choice']").Select(button => button.GetAttribute("data-choice")).ToArray());
        Assert.Equal("false", cut.Find("[data-choice='retry']").GetAttribute("aria-pressed"));
        Assert.Equal("true", cut.Find("[data-choice='not-retry']").GetAttribute("aria-pressed"));
        Assert.Equal("Continue", Assert.Single(cut.FindAll("[data-role='retry-confirm']")).TextContent);
        Assert.Contains("Not retry is selected", cut.Markup, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("J, →, or Space to confirm", cut.Markup, StringComparison.Ordinal);
        Assert.Contains("←", cut.Markup, StringComparison.Ordinal);
        Assert.Contains("→", cut.Markup, StringComparison.Ordinal);
        Assert.Equal("F", cut.Find(".retry-choice-hotkey-left").TextContent);
        Assert.Equal("J", cut.Find(".retry-choice-hotkey-right").TextContent);
    }

    private sealed class RoomListHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var path = request.RequestUri!.AbsolutePath;
            var body = path.EndsWith("/profile/groups", StringComparison.Ordinal)
                ? "[{\"id\":\"room-a\",\"name\":\"Room A\"},{\"id\":\"room-b\",\"name\":\"Room B\"}]"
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
