using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using TypingNeko.Application.Services;
using TypingNeko.Domain.Entities;
using TypingNeko.Infrastructure.Hypothesis;
using TypingNeko.Infrastructure.Persistence;

namespace TypingNeko.Application.Tests;

public sealed class HypothesisAccountTests
{
    [Fact]
    public async Task ConnectAsync_VerifiesAndProtectsCredentialForWorkspace()
    {
        await using var db = await CreateDbAsync();
        var learnerId = Guid.NewGuid();
        var handler = new ProfileHandler("acct:learner@example.org");
        var service = CreateService(db, handler);

        var status = await service.ConnectAsync(learnerId, "hypothesis-secret-token");

        Assert.Equal("connected", status.Status);
        Assert.Equal("acct:learner@example.org", status.HypothesisUserId);
        Assert.Equal("Bearer", handler.LastAuthorization?.Scheme);
        Assert.Equal("hypothesis-secret-token", handler.LastAuthorization?.Parameter);
        var connection = await db.HypothesisConnections.SingleAsync(x => x.LearnerId == learnerId);
        Assert.True(connection.IsEnabled);
        Assert.NotEqual("hypothesis-secret-token", connection.ProtectedApiToken);
        Assert.Equal("hypothesis-secret-token", await service.GetActiveCredentialAsync(learnerId));
    }

    [Fact]
    public async Task FailedReplacement_PreservesPreviousCredentialAndIdentity()
    {
        await using var db = await CreateDbAsync();
        var learnerId = Guid.NewGuid();
        var handler = new ProfileHandler("acct:first@example.org");
        var service = CreateService(db, handler);
        await service.ConnectAsync(learnerId, "valid-token");
        var previousCiphertext = (await db.HypothesisConnections.SingleAsync()).ProtectedApiToken;
        handler.UserId = null;

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.ConnectAsync(learnerId, "invalid-replacement"));

        var connection = await db.HypothesisConnections.SingleAsync();
        Assert.Equal(previousCiphertext, connection.ProtectedApiToken);
        Assert.Equal("acct:first@example.org", connection.HypothesisUserId);
        Assert.Equal("valid-token", await service.GetActiveCredentialAsync(learnerId));
    }

    [Fact]
    public async Task DisconnectAsync_RemovesCredentialButRetainsLearnerData()
    {
        await using var db = await CreateDbAsync();
        var learnerId = Guid.NewGuid();
        var service = CreateService(db, new ProfileHandler("acct:learner@example.org"));
        db.Learners.Add(new Learner { Id = learnerId, GoogleSubject = "google-subject" });
        await db.SaveChangesAsync();
        await service.ConnectAsync(learnerId, "valid-token");

        await service.DisconnectAsync(learnerId);

        var connection = await db.HypothesisConnections.SingleAsync();
        Assert.False(connection.IsEnabled);
        Assert.Null(connection.ProtectedApiToken);
        Assert.Equal("disconnected", (await service.GetStatusAsync(learnerId)).Status);
        Assert.Null(await service.GetActiveCredentialAsync(learnerId));
        Assert.Equal("google-subject", (await db.Learners.SingleAsync()).GoogleSubject);
    }

    [Fact]
    public async Task Connections_AreIsolatedBetweenLearnerWorkspaces()
    {
        await using var db = await CreateDbAsync();
        var firstLearnerId = Guid.NewGuid();
        var secondLearnerId = Guid.NewGuid();
        var handler = new ProfileHandler("acct:first@example.org");
        var service = CreateService(db, handler);
        await service.ConnectAsync(firstLearnerId, "first-token");
        handler.UserId = "acct:second@example.org";
        await service.ConnectAsync(secondLearnerId, "second-token");

        Assert.Equal("first-token", await service.GetActiveCredentialAsync(firstLearnerId));
        Assert.Equal("second-token", await service.GetActiveCredentialAsync(secondLearnerId));
        Assert.Equal("acct:first@example.org", (await service.GetStatusAsync(firstLearnerId)).HypothesisUserId);
        Assert.Equal("acct:second@example.org", (await service.GetStatusAsync(secondLearnerId)).HypothesisUserId);
    }

    private static HypothesisAccountService CreateService(TypingNekoDbContext db, ProfileHandler handler)
    {
        var client = new HttpClient(handler) { BaseAddress = new Uri("https://hypothes.is/api/") };
        var api = new HypothesisApiClient(client);
        return new HypothesisAccountService(db, api, new EphemeralDataProtectionProvider());
    }

    private static async Task<TypingNekoDbContext> CreateDbAsync()
    {
        var options = new DbContextOptionsBuilder<TypingNekoDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;
        var db = new TypingNekoDbContext(options);
        await db.Database.OpenConnectionAsync();
        await db.Database.EnsureCreatedAsync();
        return db;
    }

    private sealed class ProfileHandler(string? userId) : HttpMessageHandler
    {
        public string? UserId { get; set; } = userId;
        public AuthenticationHeaderValue? LastAuthorization { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastAuthorization = request.Headers.Authorization;
            var body = UserId is null ? "{\"userid\":null}" : $"{{\"userid\":\"{UserId}\"}}";
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            });
        }
    }
}
