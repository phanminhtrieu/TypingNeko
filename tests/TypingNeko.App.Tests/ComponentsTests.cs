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
        await new HypothesisAccountService(db, api, dataProtection).ConnectAsync(learnerId, "test-token");

        var cut = context.Render<Home>();

        Assert.Contains("Room A", cut.Markup, StringComparison.Ordinal);
        Assert.Contains("Room B", cut.Markup, StringComparison.Ordinal);
        Assert.Equal(2, cut.FindAll("article.room-card").Count);
        Assert.Equal(2, cut.FindAll("button").Count(button => button.TextContent.Contains("Sync this room", StringComparison.Ordinal)));
        Assert.DoesNotContain("Sync all", cut.Markup, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Sync from Hypothesis", cut.Markup, StringComparison.OrdinalIgnoreCase);

        await cut.Find("article.room-card button.primary-button").ClickAsync();
        Assert.Contains("No highlights with your configured tags", cut.Markup, StringComparison.Ordinal);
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
