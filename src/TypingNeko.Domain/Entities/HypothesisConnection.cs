using TypingNeko.Domain.Enums;

namespace TypingNeko.Domain.Entities;

public sealed class HypothesisConnection
{
    public Guid LearnerId { get; set; }
    public string? HypothesisUserId { get; set; }
    public bool IsEnabled { get; set; } = true;
    public DateTimeOffset? LastSuccessfulSyncUtc { get; set; }
    public SyncStatus LastSyncStatus { get; set; } = SyncStatus.None;
}
