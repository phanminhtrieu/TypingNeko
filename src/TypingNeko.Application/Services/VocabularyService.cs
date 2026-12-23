using Microsoft.EntityFrameworkCore;
using TypingNeko.Application.Contracts;
using TypingNeko.Domain.Entities;
using TypingNeko.Domain.Services;
using TypingNeko.Infrastructure.Persistence;

namespace TypingNeko.Application.Services;

public sealed class VocabularyService(TypingNekoDbContext db)
{
    public async Task<IReadOnlyList<VocabularyDto>> SearchAsync(Guid learnerId, string groupId, string? query = null, bool activeOnly = true)
    {
        var entries = db.VocabularyEntries.AsNoTracking().Where(x => x.LearnerId == learnerId && x.GroupId == groupId);
        if (activeOnly) entries = entries.Where(x => x.IsActive);
        if (!string.IsNullOrWhiteSpace(query))
        {
            var normalized = TypingRules.Normalize(query);
            entries = entries.Where(x => x.NormalizedText.Contains(normalized));
        }

        var orderedEntries = await entries.OrderBy(x => x.DisplayText).ToListAsync();
        var annotations = await db.HypothesisAnnotations.AsNoTracking()
            .Where(a => a.LearnerId == learnerId && a.GroupId == groupId)
            .ToListAsync();
        var firstAnnotationByText = annotations
            .GroupBy(a => a.HighlightText, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);

        return orderedEntries.Select(entry =>
        {
            firstAnnotationByText.TryGetValue(entry.DisplayText, out var annotation);
            return new VocabularyDto(entry.Id, entry.DisplayText, entry.IsActive,
                annotation?.Uri, annotation?.Id.ToString(), entry.IsPhraseConfirmed, entry.GroupId);
        }).ToList();
    }

    public async Task UpdateAsync(Guid learnerId, string groupId, Guid vocabularyId, bool? isActive, bool? isPhraseConfirmed)
    {
        var entry = await db.VocabularyEntries.SingleOrDefaultAsync(x => x.Id == vocabularyId && x.LearnerId == learnerId && x.GroupId == groupId)
            ?? throw new InvalidOperationException("Vocabulary entry was not found.");

        if (isActive is not null)
        {
            entry.IsActive = isActive.Value;
            entry.RemovedAtUtc = isActive.Value ? null : DateTimeOffset.UtcNow;
        }
        if (isPhraseConfirmed is not null) entry.IsPhraseConfirmed = isPhraseConfirmed.Value;
        await db.SaveChangesAsync();
    }
}
