using System.Text.Json.Serialization;

namespace TypingNeko.Infrastructure.Hypothesis;

public sealed class HypothesisSearchResponse
{
    [JsonPropertyName("rows")]
    public List<HypothesisAnnotationResponse>? Rows { get; set; } = [];
}

public sealed class HypothesisProfileResponse
{
    [JsonPropertyName("userid")]
    public string? UserId { get; set; }
}

public sealed class HypothesisGroupResponse
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;
    [JsonPropertyName("name")]
    public string? Name { get; set; }
    [JsonPropertyName("type")]
    public string? Type { get; set; }
    [JsonPropertyName("scoped")]
    public bool Scoped { get; set; }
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
    [JsonPropertyName("created")]
    public DateTimeOffset? Created { get; set; }
    [JsonPropertyName("updated")]
    public DateTimeOffset? Updated { get; set; }
    [JsonPropertyName("target")]
    public List<HypothesisTarget> Target { get; set; } = [];
    [JsonPropertyName("user")]
    public string? User { get; set; }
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
    [JsonPropertyName("prefix")]
    public string? Prefix { get; set; }
    [JsonPropertyName("suffix")]
    public string? Suffix { get; set; }
}
