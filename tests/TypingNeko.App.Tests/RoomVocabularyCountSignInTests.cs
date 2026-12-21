using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TypingNeko.App.Authentication;
using TypingNeko.Domain.Entities;
using TypingNeko.Infrastructure.Persistence;

namespace TypingNeko.App.Tests;

public sealed class RoomVocabularyCountSignInTests
{
    [Fact]
    public async Task SignInTicket_ContainsOnlyActiveCountsForAuthenticatedWorkspace()
    {
        await using var factory = new CookieAuthenticationWebApplicationFactory();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TypingNekoDbContext>();

        var firstWorkspace = await SeedWorkspaceAsync(db, "count-subject-a", "room-a", true);
        await SeedWorkspaceAsync(db, "count-subject-b", "room-a", true);

        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        });

        var response = await client.GetAsync("/__test/signin?subject=count-subject-a");
        var setCookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        var cookieValue = ExtractCookie(setCookie);
        var options = factory.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(CookieAuthenticationDefaults.AuthenticationScheme);
        var ticket = options.TicketDataFormat.Unprotect(cookieValue);

        Assert.NotNull(ticket);
        var claim = ticket!.Principal?.FindFirst(RoomVocabularyCountSnapshot.ClaimType)?.Value;
        var countOptions = factory.Services.GetRequiredService<IOptions<RoomCountCookieOptions>>().Value;
        Assert.True(RoomVocabularyCountSnapshot.TryDecode(claim, countOptions.Version, out var snapshot));
        Assert.NotNull(snapshot);
        Assert.True(snapshot!.Counts.ContainsKey("room-a"));
        Assert.Equal(firstWorkspace.Id.ToString(), ticket.Principal?.FindFirst(GoogleWorkspaceClaimsTransformation.WorkspaceIdClaim)?.Value);
    }

    private static async Task<Learner> SeedWorkspaceAsync(TypingNekoDbContext db, string subject, string groupId, bool isActive)
    {
        var learner = new Learner { Id = Guid.NewGuid(), GoogleSubject = subject, GoogleEmail = subject + "@test" };
        db.Learners.Add(learner);
        db.VocabularyEntries.Add(new VocabularyEntry
        {
            LearnerId = learner.Id,
            GroupId = groupId,
            DisplayText = "test",
            NormalizedText = "test",
            IsActive = isActive
        });
        await db.SaveChangesAsync();
        return learner;
    }

    private static string ExtractCookie(string setCookie)
    {
        var separator = setCookie.IndexOf('=', StringComparison.Ordinal);
        var semicolon = setCookie.IndexOf(';', separator + 1);
        return setCookie.Substring(separator + 1, semicolon - separator - 1);
    }
}
