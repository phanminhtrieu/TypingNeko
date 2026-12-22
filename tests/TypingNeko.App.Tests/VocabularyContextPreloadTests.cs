using Bunit;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TypingNeko.App.Authentication;
using TypingNeko.App.Components.Pages;
using TypingNeko.App.Services;
using TypingNeko.Application.Services;
using TypingNeko.Domain.Entities;
using TypingNeko.Domain.Services;
using TypingNeko.Infrastructure.Hypothesis;
using TypingNeko.Infrastructure.Persistence;

namespace TypingNeko.App.Tests;

public sealed class VocabularyContextPreloadTests
{
    [Fact]
    public async Task TypingPage_BlocksInputUntilMatchingSessionPreloadCompletes()
    {
        using var context = new BunitContext();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        await using var db = await ConfigurePracticeServicesAsync(context);

        context.Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>()
            .NavigateTo("https://localhost/typing?groupId=room-a");
        var cut = context.Render<TypingTest>();
        Assert.False(GetPrivateField<bool>(cut.Instance, "contextsReady"));
        var typingArea = cut.Find(".single-word-test");
        Assert.Equal("true", typingArea.GetAttribute("aria-busy"));
        Assert.Equal("true", typingArea.GetAttribute("aria-disabled"));
        Assert.False(cut.Find("[data-role='context-preload-status']").HasAttribute("hidden"));

        var sessionId = GetPrivateField<Guid?>(cut.Instance, "sessionId")!.Value;
        await cut.Instance.MarkContextsReadyFromClientAsync(Guid.NewGuid());

        Assert.Equal("true", cut.Find(".single-word-test").GetAttribute("aria-busy"));
        Assert.False(cut.Find("[data-role='context-preload-status']").HasAttribute("hidden"));

        await cut.Instance.MarkContextsReadyFromClientAsync(sessionId);

        Assert.Equal("false", cut.Find(".single-word-test").GetAttribute("aria-busy"));
        Assert.Equal("false", cut.Find(".single-word-test").GetAttribute("aria-disabled"));
        Assert.True(cut.Find("[data-role='context-preload-status']").HasAttribute("hidden"));
        Assert.Contains(context.JSInterop.Invocations, invocation => invocation.Identifier == "import");
        Assert.Contains(context.JSInterop.Invocations, invocation => invocation.Identifier.Contains("startPracticeSession", StringComparison.Ordinal));
    }

    private static T? GetPrivateField<T>(object instance, string name)
        => (T?)instance.GetType().GetField(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.GetValue(instance);

    private static async Task<TypingNekoDbContext> ConfigurePracticeServicesAsync(BunitContext context)
    {
        var options = new DbContextOptionsBuilder<TypingNekoDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;
        var db = new TypingNekoDbContext(options);
        await db.Database.OpenConnectionAsync();
        await db.Database.EnsureCreatedAsync();

        var learnerId = Guid.NewGuid();
        var entry = new VocabularyEntry
        {
            LearnerId = learnerId,
            GroupId = "room-a",
            DisplayText = "resilience",
            NormalizedText = TypingRules.Normalize("resilience"),
            IsActive = true
        };
        db.Learners.Add(new Learner { Id = learnerId, GoogleSubject = "preload-test" });
        db.HypothesisRooms.Add(new HypothesisRoom
        {
            LearnerId = learnerId,
            GroupId = "room-a",
            Name = "Room A",
            IsMember = true
        });
        db.VocabularyEntries.Add(entry);
        db.HypothesisAnnotations.Add(new HypothesisAnnotation
        {
            Id = "annotation-preload-test",
            LearnerId = learnerId,
            GroupId = "room-a",
            Uri = "https://example.test/article",
            HighlightText = "resilience",
            ContextStatus = HypothesisContextStatus.Available,
            ContextSentence = "Building resilience takes time.",
            ContextMatchStart = 9,
            ContextMatchLength = "resilience".Length,
            ContextFetchedAtUtc = DateTimeOffset.UtcNow.AddYears(-1)
        });
        await db.SaveChangesAsync();

        context.Services.AddAuthorizationCore();
        context.Services.AddScoped<AuthenticationStateProvider>(_ => new FakeAuthenticationStateProvider(learnerId));
        context.Services.AddOptions<RoomCountCookieOptions>();
        context.Services.AddScoped<CurrentWorkspaceAccessor>();
        context.Services.AddScoped(_ => db);
        context.Services.AddSingleton<IDataProtectionProvider>(new EphemeralDataProtectionProvider());
        context.Services.AddSingleton(TimeProvider.System);
        context.Services.AddSingleton(new HypothesisApiClient(new HttpClient { BaseAddress = new Uri("https://hypothes.is/api/") }));
        context.Services.AddSingleton<ISourcePageProvider>(new SourcePageProvider(new HttpClient(), new SourceSentenceExtractor()));
        context.Services.AddScoped<VocabularyService>();
        context.Services.AddScoped<PracticeSessionService>();
        context.Services.AddScoped<DailyPracticeCalendar>();
        context.Services.AddScoped<DailyPracticeService>();
        context.Services.AddScoped<HypothesisSyncService>();
        context.Services.AddScoped<HypothesisAccountService>();
        context.Services.AddScoped<VocabularyTagService>();
        context.Services.AddScoped<VocabularyContextService>();
        context.Services.AddScoped<AnnotationCommentService>();
        context.Services.AddMemoryCache();
        context.Services.AddScoped<RoomListCacheService>();

        return db;
    }
}
