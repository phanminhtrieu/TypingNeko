using Microsoft.EntityFrameworkCore;
using TypingNeko.Application.Contracts;
using TypingNeko.Infrastructure.Persistence;

namespace TypingNeko.Application.Services;

public sealed class PracticeProgressService(TypingNekoDbContext db)
{
    public async Task<IReadOnlyList<SessionSummaryDto>> GetSessionsAsync(Guid learnerId)
    {
        var sessions = await db.PracticeSessions.AsNoTracking()
            .Where(x => x.LearnerId == learnerId)
            .Select(x => new SessionSummaryDto(x.Id, x.StartedAtUtc, x.CompletedAtUtc,
                x.WordsAttempted, x.WordsCompleted, x.AccuracyPercent, x.ElapsedMilliseconds, x.GroupId))
            .ToListAsync();

        return sessions
            .OrderByDescending(x => x.StartedAtUtc.UtcTicks)
            .ToList();
    }

    public async Task<decimal> GetLatestWordAccuracyAsync(Guid learnerId, Guid entryId)
    {
        var attempts = await (
            from attempt in db.PracticeAttempts.AsNoTracking()
            join session in db.PracticeSessions.AsNoTracking() on attempt.SessionId equals session.Id
            where attempt.VocabularyEntryId == entryId && session.LearnerId == learnerId
            select new { attempt.AccuracyPercent, attempt.StartedAtUtc })
            .ToListAsync();

        return attempts
            .OrderByDescending(x => x.StartedAtUtc.UtcTicks)
            .Select(x => x.AccuracyPercent)
            .FirstOrDefault();
    }
}
