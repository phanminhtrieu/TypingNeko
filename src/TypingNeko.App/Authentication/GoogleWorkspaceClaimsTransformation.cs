using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using TypingNeko.Application.Services;

namespace TypingNeko.App.Authentication;

public sealed class GoogleWorkspaceClaimsTransformation(
    GoogleWorkspaceService workspaces,
    IConfiguration configuration) : IClaimsTransformation
{
    public const string WorkspaceIdClaim = "urn:typingneko:workspace-id";

    public async Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        if (principal.Identity?.IsAuthenticated != true ||
            principal.HasClaim(x => x.Type == WorkspaceIdClaim))
        {
            return principal;
        }

        var subject = principal.FindFirst("sub")?.Value;
        if (string.IsNullOrWhiteSpace(subject))
        {
            return principal;
        }

        var email = principal.FindFirst("email")?.Value;
        var emailVerified = string.Equals(
            principal.FindFirst("email_verified")?.Value,
            "true",
            StringComparison.OrdinalIgnoreCase);
        var workspace = await workspaces.GetOrCreateAsync(
            subject,
            email,
            emailVerified,
            configuration["Google:LegacyDataOwnerEmail"]);

        if (principal.Identity is ClaimsIdentity identity)
        {
            identity.AddClaim(new Claim(WorkspaceIdClaim, workspace.Id.ToString()));
        }

        return principal;
    }
}
