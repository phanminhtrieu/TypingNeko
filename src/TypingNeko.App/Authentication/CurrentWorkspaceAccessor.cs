using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Options;

namespace TypingNeko.App.Authentication;

public sealed class CurrentWorkspaceAccessor(
    AuthenticationStateProvider authenticationStateProvider,
    IOptions<RoomCountCookieOptions> roomCountOptions)
{
    public async Task<Guid> GetLearnerIdAsync()
    {
        var state = await authenticationStateProvider.GetAuthenticationStateAsync();
        var value = state.User.FindFirst(GoogleWorkspaceClaimsTransformation.WorkspaceIdClaim)?.Value;
        return Guid.TryParse(value, out var learnerId)
            ? learnerId
            : throw new UnauthorizedAccessException("A signed-in TypingNeko workspace is required.");
    }

    public async Task<IReadOnlyDictionary<string, int>?> GetCachedRoomCountsAsync()
    {
        var state = await authenticationStateProvider.GetAuthenticationStateAsync();
        var claim = state.User.FindFirst(RoomVocabularyCountSnapshot.ClaimType)?.Value;
        if (!RoomVocabularyCountSnapshot.TryDecode(claim, roomCountOptions.Value.Version, out var snapshot) || snapshot is null)
            return null;
        return snapshot.Counts;
    }
}
