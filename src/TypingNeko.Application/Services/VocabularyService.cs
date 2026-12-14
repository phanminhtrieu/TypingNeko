using Microsoft.EntityFrameworkCore;
using TypingNeko.Application.Contracts;
using TypingNeko.Domain.Entities;
using TypingNeko.Domain.Services;
using TypingNeko.Infrastructure.Persistence;

namespace TypingNeko.Application.Services;

public sealed class VocabularyService(TypingNekoDbContext db)
{
    public async Task<IReadOnlyList<VocabularyDto>> SearchAsync(Guid learnerId, string? query = null, bool activeOnly = true)
    {
        var entries = db.VocabularyEntries.AsNoTracking().Where(x => x.LearnerId == learnerId);
        if (activeOnly) entries = entries.Where(x => x.IsActive);
        if (!string.IsNullOrWhiteSpace(query))
        {
            var normalized = TypingRules.Normalize(query);
            entries = entries.Where(x => x.NormalizedText.Contains(normalized));
        }

        var items = await entries.OrderBy(x => x.DisplayText).ToListAsync();
        return items.Select(x => new VocabularyDto(x.Id, x.DisplayText, x.IsActive,
            db.HypothesisAnnotations.AsNoTracking().Where(a => a.HighlightText == x.DisplayText && a.LearnerId == learnerId).Select(a => a.Uri).FirstOrDefault(),
            db.HypothesisAnnotations.AsNoTracking().Where(a => a.HighlightText == x.DisplayText && a.LearnerId == learnerId).Select(a => a.Id).FirstOrDefault(),
            x.IsPhraseConfirmed)).ToList();
    }

    public async Task UpdateAsync(Guid learnerId, Guid vocabularyId, bool? isActive, bool? isPhraseConfirmed)
    {
        var entry = await db.VocabularyEntries.SingleOrDefaultAsync(x => x.Id == vocabularyId && x.LearnerId == learnerId)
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
