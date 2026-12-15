using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace TypingNeko.Infrastructure.Hypothesis;

public sealed class HypothesisApiClient(HttpClient httpClient)
{
    public async Task<string> GetAuthenticatedUserIdAsync(string token, CancellationToken cancellationToken = default)
    {
        using var request = CreateRequest("profile", token);
        using var response = await httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        var profile = await response.Content.ReadFromJsonAsync<HypothesisProfileResponse>(cancellationToken: cancellationToken)
            ?? throw new JsonException("Hypothesis returned an empty profile response.");
        return !string.IsNullOrWhiteSpace(profile.UserId)
            ? profile.UserId
            : throw new UnauthorizedAccessException("Hypothesis did not authenticate the configured account.");
    }

    public async Task<IReadOnlyList<HypothesisGroupResponse>> GetJoinedGroupsAsync(string token, CancellationToken cancellationToken = default)
    {
        using var request = CreateRequest("profile/groups", token);
        using var response = await httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<HypothesisGroupResponse>>(cancellationToken: cancellationToken)
            ?? throw new JsonException("Hypothesis returned an invalid group list.");
    }

    public async Task<IReadOnlyList<HypothesisAnnotationResponse>> SearchAsync(string token, string groupId, CancellationToken cancellationToken = default)
    {
        EnsureToken(token);
        if (string.IsNullOrWhiteSpace(groupId))
        {
            throw new ArgumentException("A Hypothesis group ID is required.", nameof(groupId));
        }

        var offset = 0;
        const int limit = 200;
        var rows = new List<HypothesisAnnotationResponse>();

        while (true)
        {
            var query = $"search?group={Uri.EscapeDataString(groupId)}&limit={limit}&offset={offset}";

            using var request = CreateRequest(query, token);
            using var response = await httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            var page = await response.Content.ReadFromJsonAsync<HypothesisSearchResponse>(cancellationToken: cancellationToken)
                ?? throw new JsonException("Hypothesis returned an invalid annotation page.");
            if (page.Rows is null)
            {
                throw new JsonException("Hypothesis returned an annotation page without rows.");
            }
            if (page.Rows.Count == 0) break;

            rows.AddRange(page.Rows);
            if (page.Rows.Count < limit) break;
            offset += limit;
        }

        return rows;
    }

    private static HttpRequestMessage CreateRequest(string uri, string token)
    {
        EnsureToken(token);
        var request = new HttpRequestMessage(HttpMethod.Get, uri);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Trim());
        return request;
    }

    private static void EnsureToken(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            throw new ArgumentException("A Hypothesis API credential is required.", nameof(token));
        }
    }
}
