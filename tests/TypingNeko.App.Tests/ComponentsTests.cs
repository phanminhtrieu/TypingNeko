using System.Net;
using System.Text;
using Bunit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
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
        context.Services.AddSingleton<IConfiguration>(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Hypothesis:ApiToken"] = "test-token" })
            .Build());
        context.Services.AddScoped(_ => db);
        var http = new HttpClient(new RoomListHandler()) { BaseAddress = new Uri("https://hypothes.is/api/") };
        context.Services.AddScoped(_ => new HypothesisApiClient(http));
        context.Services.AddScoped<HypothesisSyncService>();

        var cut = context.Render<Home>();

        Assert.Contains("Room A", cut.Markup, StringComparison.Ordinal);
        Assert.Contains("Room B", cut.Markup, StringComparison.Ordinal);
        Assert.Equal(2, cut.FindAll("article.room-card").Count);
        Assert.Equal(2, cut.FindAll("button").Count(button => button.TextContent.Contains("Sync this room", StringComparison.Ordinal)));
        Assert.DoesNotContain("Sync all", cut.Markup, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Sync from Hypothesis", cut.Markup, StringComparison.OrdinalIgnoreCase);
    }

    private sealed class RoomListHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.RequestUri!.AbsolutePath.EndsWith("/profile/groups", StringComparison.Ordinal)
                ? "[{\"id\":\"room-a\",\"name\":\"Room A\"},{\"id\":\"room-b\",\"name\":\"Room B\"}]"
                : "{\"userid\":\"acct:test@example.org\"}";
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            });
        }
    }
}
