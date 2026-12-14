using System.Text.Json.Serialization;

namespace TypingNeko.Infrastructure.Hypothesis;

public sealed class HypothesisSearchResponse
{
    [JsonPropertyName("rows")]
    public List<HypothesisAnnotationResponse> Rows { get; set; } = [];
}

public sealed class HypothesisAnnotationResponse
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;
    [JsonPropertyName("uri")]
    public string? Uri { get; set; }
    [JsonPropertyName("text")]
    public string? Text { get; set; }
    [JsonPropertyName("tags")]
    public List<string> Tags { get; set; } = [];
    [JsonPropertyName("updated")]
    public DateTimeOffset? Updated { get; set; }
    [JsonPropertyName("target")]
    public List<HypothesisTarget> Target { get; set; } = [];
}

public sealed class HypothesisTarget
{
    [JsonPropertyName("selector")]
    public List<HypothesisSelector> Selector { get; set; } = [];
}

public sealed class HypothesisSelector
{
    [JsonPropertyName("type")]
    public string? Type { get; set; }
    [JsonPropertyName("exact")]
    public string? Exact { get; set; }
}
