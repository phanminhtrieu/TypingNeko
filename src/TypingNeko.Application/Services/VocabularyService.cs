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

        var items = await entries.OrderBy(x => x.DisplayText).ToListAsync();
        return items.Select(x => new VocabularyDto(x.Id, x.DisplayText, x.IsActive,
            db.HypothesisAnnotations.AsNoTracking().Where(a => a.HighlightText == x.DisplayText && a.LearnerId == learnerId && a.GroupId == groupId).Select(a => a.Uri).FirstOrDefault(),
            db.HypothesisAnnotations.AsNoTracking().Where(a => a.HighlightText == x.DisplayText && a.LearnerId == learnerId && a.GroupId == groupId).Select(a => a.Id).FirstOrDefault(),
            x.IsPhraseConfirmed, x.GroupId)).ToList();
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
