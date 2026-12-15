namespace TypingNeko.Domain.Entities;

public sealed class HypothesisConnection
{
    public Guid LearnerId { get; set; }
    public string? HypothesisUserId { get; set; }
    public bool IsEnabled { get; set; } = true;
    public string? ProtectedApiToken { get; set; }
    public DateTimeOffset? ConnectedAtUtc { get; set; }
    public DateTimeOffset? UpdatedAtUtc { get; set; }
}
