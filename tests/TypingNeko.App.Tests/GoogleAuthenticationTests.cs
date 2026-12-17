using System.Net;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using TypingNeko.Domain.Entities;
using TypingNeko.Infrastructure.Persistence;

namespace TypingNeko.App.Tests;

public sealed class GoogleAuthenticationTests
{
    [Fact]
    public async Task ProtectedRoutes_ChallengeAnonymousVisitors()
    {
        await using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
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
            AllowAutoRedirect = false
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
}
