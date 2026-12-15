using TypingNeko.Domain.Enums;

namespace TypingNeko.Domain.Entities;

public sealed class HypothesisRoom
{
    public const string LegacyGroupId = "legacy-unassigned";

    public Guid LearnerId { get; set; }
    public string GroupId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? GroupType { get; set; }
    public bool IsMember { get; set; }
    public DateTimeOffset? LastMembershipCheckUtc { get; set; }
    public DateTimeOffset? LastSuccessfulSyncUtc { get; set; }
    public SyncStatus LastSyncStatus { get; set; } = SyncStatus.None;
    public string? LastSyncMessage { get; set; }
}