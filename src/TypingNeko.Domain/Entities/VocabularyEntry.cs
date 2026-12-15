namespace TypingNeko.Domain.Entities;

public sealed class VocabularyEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid LearnerId { get; set; }
    public string GroupId { get; set; } = HypothesisRoom.LegacyGroupId;
    public string DisplayText { get; set; } = string.Empty;
    public string NormalizedText { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public bool IsPhraseConfirmed { get; set; }
    public DateTimeOffset? RemovedAtUtc { get; set; }
    public DateTimeOffset FirstImportedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}
