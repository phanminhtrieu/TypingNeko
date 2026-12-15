using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using TypingNeko.App.Authentication;

namespace TypingNeko.App.Tests;

internal sealed class FakeAuthenticationStateProvider(Guid learnerId) : AuthenticationStateProvider
{
    public override Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        var identity = new ClaimsIdentity(
        [
            new Claim(GoogleWorkspaceClaimsTransformation.WorkspaceIdClaim, learnerId.ToString()),
            new Claim(ClaimTypes.Name, "Test learner")
        ],
        "Test");
        return Task.FromResult(new AuthenticationState(new ClaimsPrincipal(identity)));
    }
}
