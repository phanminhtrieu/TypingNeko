using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TypingNeko.Application.Contracts;
using TypingNeko.Domain.Entities;
using TypingNeko.Infrastructure.Persistence;

namespace TypingNeko.App.Tests;

public sealed class WorkspaceIsolationTests
{
    [Fact]
    public async Task VocabularyRoute_UsesAuthenticatedWorkspaceInsteadOfRequestLearnerId()
    {
        using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();
        var learnerAId = await GetWorkspaceIdAsync(factory, client, "google-subject-a", "a@example.com");
        var learnerBId = await GetWorkspaceIdAsync(factory, client, "google-subject-b", "b@example.com");
        Assert.NotEqual(learnerAId, learnerBId);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<TypingNekoDbContext>();
            db.VocabularyEntries.Add(new VocabularyEntry
            {
                LearnerId = learnerAId,
                GroupId = HypothesisRoom.LegacyGroupId,
                DisplayText = "private-word",
                NormalizedText = "private-word",
                IsActive = true
            });
            await db.SaveChangesAsync();
        }

        client.DefaultRequestHeaders.Remove(TestAuthenticationHandler.UserHeader);
        client.DefaultRequestHeaders.Remove(TestAuthenticationHandler.EmailHeader);
        client.DefaultRequestHeaders.Add(TestAuthenticationHandler.UserHeader, "google-subject-a");
        var responseA = await client.GetAsync($"/api/vocabulary?groupId={HypothesisRoom.LegacyGroupId}&activeOnly=true&learnerId={learnerBId}");
        Assert.Equal(HttpStatusCode.OK, responseA.StatusCode);
        var wordsA = await responseA.Content.ReadFromJsonAsync<VocabularyDto[]>() ?? [];
        Assert.Contains(wordsA, entry => entry.DisplayText == "private-word");

        client.DefaultRequestHeaders.Remove(TestAuthenticationHandler.UserHeader);
        client.DefaultRequestHeaders.Add(TestAuthenticationHandler.UserHeader, "google-subject-b");
        var responseB = await client.GetAsync($"/api/vocabulary?groupId={HypothesisRoom.LegacyGroupId}&activeOnly=true&learnerId={learnerAId}");
        Assert.Equal(HttpStatusCode.OK, responseB.StatusCode);
        var wordsB = await responseB.Content.ReadFromJsonAsync<VocabularyDto[]>() ?? [];
        Assert.DoesNotContain(wordsB, entry => entry.DisplayText == "private-word");
    }

    private static async Task<Guid> GetWorkspaceIdAsync(TestWebApplicationFactory factory, HttpClient client, string subject, string email)
    {
        client.DefaultRequestHeaders.Remove(TestAuthenticationHandler.UserHeader);
        client.DefaultRequestHeaders.Remove(TestAuthenticationHandler.EmailHeader);
        client.DefaultRequestHeaders.Add(TestAuthenticationHandler.UserHeader, subject);
        client.DefaultRequestHeaders.Add(TestAuthenticationHandler.EmailHeader, email);
        var response = await client.GetAsync("/api/hypothesis/rooms");
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync();
            throw new InvalidOperationException($"Rooms endpoint failed {(int)response.StatusCode}: {body}");
        }

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TypingNekoDbContext>();
        return (await db.Learners.SingleAsync(x => x.GoogleSubject == subject)).Id;
    }
}
