namespace TypingNeko.Domain.Entities;

public sealed class HypothesisConnection
{
    public Guid LearnerId { get; set; }
    public string? HypothesisUserId { get; set; }
    public bool IsEnabled { get; set; } = true;
}
