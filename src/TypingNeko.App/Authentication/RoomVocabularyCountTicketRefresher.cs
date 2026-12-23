using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.Options;

namespace TypingNeko.App.Authentication;

public sealed class RoomVocabularyCountTicketRefresher(
    IOptions<RoomCountCookieOptions> options)
{
    public async Task RefreshAsync(HttpContext httpContext, ClaimsPrincipal principal, IReadOnlyDictionary<string, int> roomCounts)
    {
        var identity = principal.Identity as ClaimsIdentity;
        if (identity is null) return;

        identity.RemoveClaim(identity.Claims.FirstOrDefault(x => x.Type == RoomVocabularyCountSnapshot.ClaimType));
        try
        {
            var encoded = new RoomVocabularyCountSnapshot(options.Value.Version, roomCounts)
                .Encode(options.Value.MaximumProtectedCookieBytes);
            identity.AddClaim(new Claim(RoomVocabularyCountSnapshot.ClaimType, encoded));
        }
        catch (InvalidOperationException)
        {
            // Leave the count claim absent so readers use authoritative scoped lookups.
        }

        var authResult = await httpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        AuthenticationProperties properties;
        if (authResult.Succeeded && authResult.Ticket is not null)
        {
            properties = authResult.Ticket.Properties;
        }
        else
        {
            properties = new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = DateTimeOffset.UtcNow.AddDays(30)
            };
        }

        await httpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, properties);
    }
}
