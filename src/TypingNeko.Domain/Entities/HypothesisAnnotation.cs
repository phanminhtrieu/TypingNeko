namespace TypingNeko.Domain.Entities;

public sealed class HypothesisAnnotation
{
    public string Id { get; set; } = string.Empty;
    public Guid LearnerId { get; set; }
    public string GroupId { get; set; } = HypothesisRoom.LegacyGroupId;
    public string Uri { get; set; } = string.Empty;
    public string HighlightText { get; set; } = string.Empty;
    public string? CommentText { get; set; }
    public string? AuthorId { get; set; }
    public string? SelectorPrefix { get; set; }
    public string? SelectorSuffix { get; set; }
    public HypothesisContextStatus? ContextStatus { get; set; }
    public string? ContextSentence { get; set; }
    public int? ContextMatchStart { get; set; }
    public int? ContextMatchLength { get; set; }
    public DateTimeOffset? ContextFetchedAtUtc { get; set; }
    public string TagsJson { get; set; } = "[]";
    public DateTimeOffset? CreatedAtUtc { get; set; }
    public DateTimeOffset UpdatedAtUtc { get; set; }
    public DateTimeOffset LastObservedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}
