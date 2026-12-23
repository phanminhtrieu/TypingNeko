using System.Net;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TypingNeko.App.Authentication;
using TypingNeko.Domain.Entities;
using TypingNeko.Infrastructure.Persistence;

namespace TypingNeko.App.Tests;

public sealed class GoogleAuthenticationTests
{
    [Fact]
    public async Task Login_IssuesPersistentCookieWithFixedThirtyDayExpiration()
    {
        await using var factory = new CookieAuthenticationWebApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        });
        var startedAt = DateTimeOffset.UtcNow;

        var login = await client.GetAsync("/__test/signin");

        Assert.Equal(HttpStatusCode.NoContent, login.StatusCode);
        var setCookie = Assert.Single(login.Headers.GetValues("Set-Cookie"));
        Assert.Contains("expires=", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("httponly", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", setCookie, StringComparison.OrdinalIgnoreCase);
        var cookieValue = ExtractCookieValue(setCookie);
        var cookieOptions = factory.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(CookieAuthenticationDefaults.AuthenticationScheme);
        var ticket = cookieOptions.TicketDataFormat.Unprotect(cookieValue);

        Assert.NotNull(ticket);
        Assert.True(ticket.Properties.IsPersistent);
        Assert.False(cookieOptions.SlidingExpiration);
        Assert.Equal(TimeSpan.FromDays(30), cookieOptions.ExpireTimeSpan);
        Assert.NotNull(ticket.Properties.ExpiresUtc);
        Assert.InRange(ticket.Properties.ExpiresUtc.Value, startedAt.AddDays(30).AddSeconds(-10), startedAt.AddDays(30).AddSeconds(10));

        using var reopenedBrowser = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        });
        reopenedBrowser.DefaultRequestHeaders.Add("Cookie", $"TypingNeko.Auth={cookieValue}");
        var resumed = await reopenedBrowser.GetAsync("/api/hypothesis/connection");
        Assert.Equal(HttpStatusCode.OK, resumed.StatusCode);
    }

    [Fact]
    public async Task ProtectedRoute_RejectsExpiredPersistentCookie()
    {
        await using var factory = new CookieAuthenticationWebApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        });
        var login = await client.GetAsync("/__test/signin");
        var cookieValue = ExtractCookieValue(Assert.Single(login.Headers.GetValues("Set-Cookie")));
        var cookieOptions = factory.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(CookieAuthenticationDefaults.AuthenticationScheme);
        var validTicket = cookieOptions.TicketDataFormat.Unprotect(cookieValue);
        Assert.NotNull(validTicket);
        validTicket.Properties.ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(-1);
        var expiredCookie = cookieOptions.TicketDataFormat.Protect(validTicket);

        using var expiredClient = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        });
        expiredClient.DefaultRequestHeaders.Add("Cookie", $"TypingNeko.Auth={expiredCookie}");
        var response = await expiredClient.GetAsync("/api/hypothesis/connection");

        Assert.NotEqual(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GoogleChallenge_UsesPersistentPropertiesAndFixedExpiration()
    {
        await using var factory = new CookieAuthenticationWebApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        });
        var response = await client.GetAsync("/auth/login?returnUrl=%2F");

        Assert.True(response.StatusCode == HttpStatusCode.Redirect,
            $"Expected Google redirect, got {(int)response.StatusCode} {response.StatusCode}. Location: {response.Headers.Location}; Body: {await response.Content.ReadAsStringAsync()}");
        var location = Assert.IsType<Uri>(response.Headers.Location);
        var query = QueryHelpers.ParseQuery(location.Query);
        Assert.True(query.ContainsKey("state"), $"Expected OIDC state query parameter in redirect: {location}");
        var state = query["state"].ToString();
        var openIdOptions = factory.Services.GetRequiredService<IOptionsMonitor<OpenIdConnectOptions>>()
            .Get(OpenIdConnectDefaults.AuthenticationScheme);
        var properties = openIdOptions.StateDataFormat.Unprotect(state);

        Assert.NotNull(properties);
        Assert.True(properties.IsPersistent);
        var cookieOptions = factory.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(CookieAuthenticationDefaults.AuthenticationScheme);
        Assert.False(cookieOptions.SlidingExpiration);
        Assert.Equal(TimeSpan.FromDays(30), cookieOptions.ExpireTimeSpan);
    }

    [Fact]
    public async Task Logout_ClearsCookieAndNextGoogleChallengeShowsAccountChooser()
    {
        await using var factory = new CookieAuthenticationWebApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = true
        });
        var signIn = await client.GetAsync("/__test/signin?subject=logout-test-subject");
        Assert.False(string.IsNullOrEmpty(ExtractCookieValue(Assert.Single(signIn.Headers.GetValues("Set-Cookie")))));

        var logout = await client.PostAsync("/auth/logout", content: null);

        Assert.Equal(HttpStatusCode.Redirect, logout.StatusCode);
        var setCookies = logout.Headers.GetValues("Set-Cookie").ToArray();
        Assert.Contains(setCookies, value => value.StartsWith("TypingNeko.Auth=", StringComparison.Ordinal));
        var accountSelectionCookie = Assert.Single(setCookies, value => value.StartsWith("TypingNeko.SelectGoogleAccount=", StringComparison.Ordinal));
        Assert.Contains("httponly", accountSelectionCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("max-age=2592000", accountSelectionCookie, StringComparison.OrdinalIgnoreCase);

        var protectedResponse = await client.GetAsync("/api/hypothesis/connection");
        Assert.NotEqual(HttpStatusCode.OK, protectedResponse.StatusCode);

        using var nextSignInClient = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        });
        var accountSelectionValue = ExtractCookieValue(accountSelectionCookie);
        nextSignInClient.DefaultRequestHeaders.Add("Cookie", $"TypingNeko.SelectGoogleAccount={accountSelectionValue}");
        var nextSignIn = await nextSignInClient.GetAsync("/auth/login?returnUrl=%2F");
        var googleLocation = Assert.IsType<Uri>(nextSignIn.Headers.Location);
        var googleQuery = QueryHelpers.ParseQuery(googleLocation.Query);

        Assert.Equal("select_account", googleQuery["prompt"].ToString());

        using var laterSignInClient = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        });
        var laterSignIn = await laterSignInClient.GetAsync("/auth/login?returnUrl=%2F");
        var laterLocation = Assert.IsType<Uri>(laterSignIn.Headers.Location);
        var laterQuery = QueryHelpers.ParseQuery(laterLocation.Query);
        Assert.False(laterQuery.ContainsKey("prompt"));

        var secondAccountSignIn = await client.GetAsync("/__test/signin?subject=google-subject-b");
        var secondAccountCookie = ExtractCookieValue(Assert.Single(secondAccountSignIn.Headers.GetValues("Set-Cookie")));
        var cookieOptions = factory.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(CookieAuthenticationDefaults.AuthenticationScheme);
        var secondAccountTicket = cookieOptions.TicketDataFormat.Unprotect(secondAccountCookie);
        Assert.NotNull(secondAccountTicket);
        Assert.Equal("google-subject-b", secondAccountTicket.Principal?.FindFirst("sub")?.Value);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TypingNekoDbContext>();
        var firstWorkspace = Assert.Single(db.Learners.Where(learner => learner.GoogleSubject == "logout-test-subject"));
        var secondWorkspace = Assert.Single(db.Learners.Where(learner => learner.GoogleSubject == "google-subject-b"));
        Assert.NotEqual(firstWorkspace.Id, secondWorkspace.Id);
        Assert.Equal(secondWorkspace.Id.ToString(), secondAccountTicket.Principal?.FindFirst(GoogleWorkspaceClaimsTransformation.WorkspaceIdClaim)?.Value);
    }

    [Fact]
    public async Task ProtectedRoutes_ChallengeAnonymousVisitors()
    {
        await using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        });

        foreach (var route in new[]
        {
            "/",
            "/api/hypothesis/rooms",
            "/api/hypothesis/connection",
            "/api/vocabulary-tags",
            $"/api/vocabulary?groupId={TypingNeko.Domain.Entities.HypothesisRoom.LegacyGroupId}&activeOnly=true"
        })
        {
            var response = await client.GetAsync(route);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }
    }

    [Fact]
    public async Task AuthenticatedGoogleIdentity_CreatesWorkspaceAndSignOutEndsSession()
    {
        await using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        });
        client.DefaultRequestHeaders.Add(TestAuthenticationHandler.UserHeader, "google-subject-a");
        client.DefaultRequestHeaders.Add(TestAuthenticationHandler.EmailHeader, "a@example.com");

        var response = await client.GetAsync("/api/hypothesis/connection");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<TypingNekoDbContext>();
            var learner = Assert.Single(db.Learners.Where(x => x.GoogleSubject == "google-subject-a"));
            Assert.Equal("a@example.com", learner.GoogleEmail);
        }

        var signOut = await client.PostAsync("/auth/logout", content: null);
        Assert.Equal(HttpStatusCode.Redirect, signOut.StatusCode);

        client.DefaultRequestHeaders.Remove(TestAuthenticationHandler.UserHeader);
        client.DefaultRequestHeaders.Remove(TestAuthenticationHandler.EmailHeader);
        var afterSignOut = await client.GetAsync("/api/hypothesis/rooms");
        Assert.Equal(HttpStatusCode.Unauthorized, afterSignOut.StatusCode);
    }

    private static string ExtractCookieValue(string setCookieHeader)
    {
        var cookiePair = setCookieHeader.Split(';', 2)[0];
        var separatorIndex = cookiePair.IndexOf('=');
        Assert.True(separatorIndex > 0);
        return cookiePair[(separatorIndex + 1)..];
    }
}
