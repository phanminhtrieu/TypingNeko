namespace TypingNeko.Domain.Entities;

public sealed class HypothesisAnnotation
{
    public string Id { get; set; } = string.Empty;
    public Guid LearnerId { get; set; }
    public string GroupId { get; set; } = HypothesisRoom.LegacyGroupId;
    public string Uri { get; set; } = string.Empty;
    public string HighlightText { get; set; } = string.Empty;
    public string TagsJson { get; set; } = "[]";
    public DateTimeOffset UpdatedAtUtc { get; set; }
    public DateTimeOffset LastObservedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}
