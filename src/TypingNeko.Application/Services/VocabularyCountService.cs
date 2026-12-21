using Microsoft.EntityFrameworkCore;
using TypingNeko.Infrastructure.Persistence;

namespace TypingNeko.Application.Services;

public sealed class VocabularyCountService(TypingNekoDbContext db)
{
    public async Task<IReadOnlyDictionary<string, int>> GetAllActiveCountsAsync(
        Guid learnerId,
        CancellationToken cancellationToken = default)
        => await db.VocabularyEntries.AsNoTracking()
            .Where(x => x.LearnerId == learnerId && x.IsActive)
            .GroupBy(x => x.GroupId)
            .ToDictionaryAsync(x => x.Key, x => x.Count(), cancellationToken);

    public async Task<int> GetActiveCountAsync(
        Guid learnerId,
        string groupId,
        CancellationToken cancellationToken = default)
        => await db.VocabularyEntries.AsNoTracking()
            .CountAsync(x => x.LearnerId == learnerId && x.GroupId == groupId && x.IsActive, cancellationToken);
}
