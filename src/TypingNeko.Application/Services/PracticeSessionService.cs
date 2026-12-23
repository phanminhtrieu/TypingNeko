using Microsoft.EntityFrameworkCore;
using TypingNeko.Application.Contracts;
using TypingNeko.Domain.Entities;
using TypingNeko.Domain.Enums;
using TypingNeko.Domain.Services;
using TypingNeko.Infrastructure.Persistence;

namespace TypingNeko.Application.Services;

public sealed class PracticeSessionService(TypingNekoDbContext db)
{
    public async Task<SessionResultDto> StartAsync(Guid learnerId, string groupId, IReadOnlyCollection<Guid> entryIds)
    {
        if (entryIds.Count == 0) throw new InvalidOperationException("A practice session requires at least one active vocabulary entry.");

        var entries = await db.VocabularyEntries
            .Where(x => x.LearnerId == learnerId && x.GroupId == groupId && x.IsActive && entryIds.Contains(x.Id))
            .ToListAsync();
        if (entries.Count == 0 || entries.Count != entryIds.Distinct().Count())
            throw new InvalidOperationException("Selected entries must be active vocabulary from the chosen room.");

        var session = new PracticeSession
        {
            LearnerId = learnerId,
            GroupId = groupId,
            StartedAtUtc = DateTimeOffset.UtcNow,
            Status = SessionStatus.Active
        };
        db.PracticeSessions.Add(session);
        await db.SaveChangesAsync();
        return new SessionResultDto(session.Id, 0, 0, 100m, 0);
    }

    public async Task<AttemptResult> SubmitAttemptAsync(Guid sessionId, Guid learnerId, Guid entryId, string typedText)
    {
        var session = await db.PracticeSessions
            .Include(x => x.DailyPracticeAssignment)
            .SingleOrDefaultAsync(x => x.Id == sessionId && x.LearnerId == learnerId)
            ?? throw new InvalidOperationException("Practice session was not found.");
        if (session.Status != SessionStatus.Active)
            throw new InvalidOperationException("Practice session is no longer active.");

        string targetText;
        if (session.DailyPracticeAssignmentId is Guid assignmentId)
        {
            var word = await db.DailyPracticeAssignmentWords
                .SingleOrDefaultAsync(x => x.Id == entryId && x.AssignmentId == assignmentId)
                ?? throw new InvalidOperationException("The typing target is not part of this daily practice section.");
            targetText = word.DisplayTextSnapshot;
        }
        else
        {
            targetText = await db.VocabularyEntries
                .Where(x => x.Id == entryId && x.LearnerId == learnerId && (session.GroupId == null || x.GroupId == session.GroupId))
                .Select(x => x.DisplayText)
                .SingleOrDefaultAsync()
                ?? throw new InvalidOperationException("Vocabulary entry was not found.");
        }

        Guid? dailyWordId = session.DailyPracticeAssignmentId is Guid ? entryId : null;
        var existingCount = dailyWordId.HasValue
            ? await db.PracticeAttempts.CountAsync(x => x.SessionId == sessionId && x.DailyPracticeAssignmentWordId == dailyWordId)
            : await db.PracticeAttempts.CountAsync(x => x.SessionId == sessionId && x.VocabularyEntryId == entryId);
        var comparison = TypingRules.CompareCaseInsensitive(targetText, typedText);
        var attempt = new PracticeAttempt
        {
            SessionId = sessionId,
            VocabularyEntryId = entryId,
            DailyPracticeAssignmentWordId = dailyWordId,
            DisplayTextSnapshot = targetText,
            TypedText = typedText,
            AccuracyPercent = comparison.AccuracyPercent,
            ErrorCount = comparison.ErrorCount,
            AttemptNumber = existingCount + 1,
            Status = comparison.IsExact ? AttemptStatus.Completed : AttemptStatus.Incorrect,
            Completed = comparison.IsExact,
            StartedAtUtc = DateTimeOffset.UtcNow,
            CompletedAtUtc = comparison.IsExact ? DateTimeOffset.UtcNow : null
        };
        db.PracticeAttempts.Add(attempt);

        session.WordsAttempted = await db.PracticeAttempts.CountAsync(x => x.SessionId == sessionId && x.Status == AttemptStatus.Incorrect);
        session.WordsAttempted += await db.PracticeAttempts.CountAsync(x => x.SessionId == sessionId && x.Status == AttemptStatus.Completed);
        if (comparison.IsExact) session.WordsCompleted++;

        await db.SaveChangesAsync();

        return new AttemptResult(comparison.IsExact, comparison.AccuracyPercent,
            comparison.ErrorPositions.OrderBy(x => x).ToArray(), attempt.AttemptNumber, !comparison.IsExact);
    }

    public async Task<SessionResultDto> CompleteAsync(Guid sessionId, Guid learnerId)
    {
        var session = await db.PracticeSessions.SingleOrDefaultAsync(x => x.Id == sessionId && x.LearnerId == learnerId)
            ?? throw new InvalidOperationException("Practice session was not found.");
        if (session.Status != SessionStatus.Active)
        {
            if (session.Status == SessionStatus.Completed)
                return new SessionResultDto(session.Id, session.WordsAttempted, session.WordsCompleted, session.AccuracyPercent, session.ElapsedMilliseconds);

            throw new InvalidOperationException("Practice session is no longer active.");
        }

        if (session.DailyPracticeAssignmentId is Guid assignmentId)
        {
            var assignedWordIds = await db.DailyPracticeAssignmentWords
                .Where(x => x.AssignmentId == assignmentId)
                .Select(x => x.Id)
                .ToListAsync();
            var completedWordIds = await db.PracticeAttempts
                .Where(x => x.SessionId == sessionId && x.Completed)
                .Select(x => x.DailyPracticeAssignmentWordId)
                .Where(x => x.HasValue)
                .Select(x => x!.Value)
                .Distinct()
                .ToListAsync();
            if (assignedWordIds.Count == 0 || assignedWordIds.Except(completedWordIds).Any())
                throw new InvalidOperationException("A daily practice session cannot complete until every assigned word is completed.");
        }
        var attempts = await db.PracticeAttempts.Where(x => x.SessionId == sessionId).ToListAsync();

        session.Status = SessionStatus.Completed;
        session.CompletedAtUtc = DateTimeOffset.UtcNow;
        session.ElapsedMilliseconds = Math.Max(0, (long)(session.CompletedAtUtc.Value - session.StartedAtUtc).TotalMilliseconds);
        if (session.DailyPracticeAssignmentId is not null)
        {
            session.WordsAttempted = attempts
                .Where(x => x.DailyPracticeAssignmentWordId.HasValue)
                .Select(x => x.DailyPracticeAssignmentWordId!.Value)
                .Distinct().Count();
            session.WordsCompleted = attempts
                .Where(x => x.Completed && x.DailyPracticeAssignmentWordId.HasValue)
                .Select(x => x.DailyPracticeAssignmentWordId!.Value)
                .Distinct().Count();
        }
        else
        {
            session.WordsAttempted = attempts.Select(x => x.VocabularyEntryId).Distinct().Count();
            session.WordsCompleted = attempts.Where(x => x.Completed).Select(x => x.VocabularyEntryId).Distinct().Count();
        }
        session.AccuracyPercent = attempts.Count == 0 ? 100m : attempts.Average(x => x.AccuracyPercent);

        await db.SaveChangesAsync();
        return new SessionResultDto(session.Id, session.WordsAttempted, session.WordsCompleted, session.AccuracyPercent, session.ElapsedMilliseconds);
    }
}
