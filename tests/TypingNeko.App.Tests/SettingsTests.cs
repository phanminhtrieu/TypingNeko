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
using TypingNeko.Infrastructure.Hypothesis;
using TypingNeko.Infrastructure.Persistence;

namespace TypingNeko.App.Tests;

public sealed class SettingsTests
{
    [Fact]
    public async Task Settings_ClearsHypothesisCredentialAndNeverRendersIt()
    {
        var options = new DbContextOptionsBuilder<TypingNekoDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;
        await using var db = new TypingNekoDbContext(options);
        await db.Database.OpenConnectionAsync();
        await db.Database.EnsureCreatedAsync();

        using var context = new BunitContext();
        var learnerId = Guid.NewGuid();
        db.Learners.Add(new TypingNeko.Domain.Entities.Learner { Id = learnerId, GoogleSubject = "settings-user" });
        await db.SaveChangesAsync();
        context.Services.AddAuthorizationCore();
        context.Services.AddScoped<AuthenticationStateProvider>(_ => new FakeAuthenticationStateProvider(learnerId));
        context.Services.AddScoped<CurrentWorkspaceAccessor>();
        context.Services.AddScoped(_ => db);
        context.Services.AddSingleton<IDataProtectionProvider>(new EphemeralDataProtectionProvider());
        context.Services.AddScoped(_ => new HypothesisApiClient(new HttpClient(new ProfileHandler())
        {
            BaseAddress = new Uri("https://hypothes.is/api/")
        }));
        context.Services.AddScoped<HypothesisAccountService>();
        context.Services.AddScoped<VocabularyTagService>();

        var cut = context.Render<Settings>();
        cut.Find("#hypothesis-api-key").Input("credential-must-not-be-rendered");
        await cut.Find("button[type='submit']").ClickAsync();

        Assert.Contains("Connected", cut.Markup, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("credential-must-not-be-rendered", cut.Markup, StringComparison.Ordinal);
        Assert.NotEqual("credential-must-not-be-rendered", (await db.HypothesisConnections.SingleAsync()).ProtectedApiToken);
        Assert.Contains("vocab", cut.Markup, StringComparison.Ordinal);

        cut.Find("#new-vocabulary-tag").Change("reading-list");
        await cut.Find("button[type='submit']:last-of-type").ClickAsync();
        Assert.Contains("reading-list", cut.Markup, StringComparison.Ordinal);
    }

    private sealed class ProfileHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"userid\":\"acct:test@example.org\"}", Encoding.UTF8, "application/json")
            });
    }
}
