using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace TypingNeko.Infrastructure.Hypothesis;

public sealed class HypothesisApiClient(HttpClient httpClient)
{
    public void SetApiToken(string token)
    {
        httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    public async Task<IReadOnlyList<HypothesisAnnotationResponse>> SearchAsync(string groupId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(groupId))
        {
            throw new ArgumentException("A Hypothesis group ID is required.", nameof(groupId));
        }

        var offset = 0;
        const int limit = 200;
        var rows = new List<HypothesisAnnotationResponse>();

        while (true)
        {
            var query = $"search?group={Uri.EscapeDataString(groupId)}&tag=vocab&limit={limit}&offset={offset}";

            using var response = await httpClient.GetAsync(query, cancellationToken);
            response.EnsureSuccessStatusCode();
            var page = await response.Content.ReadFromJsonAsync<HypothesisSearchResponse>(cancellationToken: cancellationToken);
            if (page is null || page.Rows.Count == 0) break;

            rows.AddRange(page.Rows);
            if (page.Rows.Count < limit) break;
            offset += limit;
        }

        return rows;
    }
}
