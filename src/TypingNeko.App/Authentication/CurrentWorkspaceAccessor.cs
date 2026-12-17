using Microsoft.AspNetCore.Components.Authorization;

namespace TypingNeko.App.Authentication;

public sealed class CurrentWorkspaceAccessor(AuthenticationStateProvider authenticationStateProvider)
{
    public async Task<Guid> GetLearnerIdAsync()
    {
        var state = await authenticationStateProvider.GetAuthenticationStateAsync();
        var value = state.User.FindFirst(GoogleWorkspaceClaimsTransformation.WorkspaceIdClaim)?.Value;
        return Guid.TryParse(value, out var learnerId)
            ? learnerId
            : throw new UnauthorizedAccessException("A signed-in TypingNeko workspace is required.");
    }
}
