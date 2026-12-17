namespace TypingNeko.Domain.Entities;

public sealed class Learner
{
    public static readonly Guid LegacyLearnerId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public Guid Id { get; set; } = Guid.NewGuid();
    public string? GoogleSubject { get; set; }
    public string? GoogleEmail { get; set; }
    public string? VocabularyTagsJson { get; set; }
    public string DisplayName { get; set; } = "Learner";
    public string? SettingsJson { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}
