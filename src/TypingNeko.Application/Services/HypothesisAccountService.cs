using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using TypingNeko.Application.Contracts;
using TypingNeko.Domain.Entities;
using TypingNeko.Infrastructure.Hypothesis;
using TypingNeko.Infrastructure.Persistence;

namespace TypingNeko.Application.Services;

public sealed class HypothesisAccountService(
    TypingNekoDbContext db,
    HypothesisApiClient hypothesis,
    IDataProtectionProvider dataProtectionProvider)
{
    private readonly IDataProtector protector = dataProtectionProvider.CreateProtector("TypingNeko.HypothesisApiToken.v1");

    public async Task<HypothesisConnectionDto> GetStatusAsync(Guid learnerId, CancellationToken cancellationToken = default)
    {
        var connection = await db.HypothesisConnections.AsNoTracking()
            .SingleOrDefaultAsync(x => x.LearnerId == learnerId, cancellationToken);
        if (connection is null || !connection.IsEnabled || string.IsNullOrWhiteSpace(connection.ProtectedApiToken))
        {
            return new HypothesisConnectionDto("disconnected", null, null);
        }

        try
        {
            _ = protector.Unprotect(connection.ProtectedApiToken);
        }
        catch (CryptographicException)
        {
            return new HypothesisConnectionDto("reconnect-required", null, null);
        }

        return new HypothesisConnectionDto("connected", connection.HypothesisUserId, connection.ConnectedAtUtc);
    }

    public async Task<HypothesisConnectionDto> ConnectAsync(
        Guid learnerId,
        string apiToken,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(apiToken))
        {
            throw new ArgumentException("A Hypothesis API key is required.", nameof(apiToken));
        }

        var normalizedToken = apiToken.Trim();
        var userId = await hypothesis.GetAuthenticatedUserIdAsync(normalizedToken, cancellationToken);
        var connection = await db.HypothesisConnections.FindAsync([learnerId], cancellationToken);
        if (connection is null)
        {
            connection = new HypothesisConnection { LearnerId = learnerId };
            db.HypothesisConnections.Add(connection);
        }

        var now = DateTimeOffset.UtcNow;
        connection.HypothesisUserId = userId;
        connection.ProtectedApiToken = protector.Protect(normalizedToken);
        connection.IsEnabled = true;
        connection.ConnectedAtUtc = now;
        connection.UpdatedAtUtc = now;
        await db.SaveChangesAsync(cancellationToken);

        return new HypothesisConnectionDto("connected", userId, now);
    }

    public async Task DisconnectAsync(Guid learnerId, CancellationToken cancellationToken = default)
    {
        var connection = await db.HypothesisConnections.FindAsync([learnerId], cancellationToken);
        if (connection is null) return;

        connection.ProtectedApiToken = null;
        connection.HypothesisUserId = null;
        connection.IsEnabled = false;
        connection.ConnectedAtUtc = null;
        connection.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<string?> GetActiveCredentialAsync(Guid learnerId, CancellationToken cancellationToken = default)
    {
        var connection = await db.HypothesisConnections.AsNoTracking()
            .SingleOrDefaultAsync(x => x.LearnerId == learnerId, cancellationToken);
        if (connection is null || !connection.IsEnabled || string.IsNullOrWhiteSpace(connection.ProtectedApiToken))
        {
            return null;
        }

        try
        {
            return protector.Unprotect(connection.ProtectedApiToken);
        }
        catch (CryptographicException)
        {
            return null;
        }
    }
}
