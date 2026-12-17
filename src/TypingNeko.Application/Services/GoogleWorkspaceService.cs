using Microsoft.EntityFrameworkCore;
using TypingNeko.Application.Contracts;
using TypingNeko.Domain.Entities;
using TypingNeko.Infrastructure.Persistence;

namespace TypingNeko.Application.Services;

public sealed class GoogleWorkspaceService(TypingNekoDbContext db)
{
    public static Guid LegacyLearnerId => Learner.LegacyLearnerId;

    public async Task<GoogleWorkspaceDto> GetOrCreateAsync(
        string googleSubject,
        string? email,
        bool isEmailVerified,
        string? legacyDataOwnerEmail,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(googleSubject))
        {
            throw new ArgumentException("A validated Google subject is required.", nameof(googleSubject));
        }

        var normalizedSubject = googleSubject.Trim();
        var normalizedEmail = isEmailVerified && !string.IsNullOrWhiteSpace(email)
            ? email.Trim()
            : null;
        var existing = await db.Learners.SingleOrDefaultAsync(
            x => x.GoogleSubject == normalizedSubject,
            cancellationToken);
        if (existing is not null)
        {
            if (normalizedEmail is not null && !string.Equals(existing.GoogleEmail, normalizedEmail, StringComparison.Ordinal))
            {
                existing.GoogleEmail = normalizedEmail;
                await db.SaveChangesAsync(cancellationToken);
            }

            return ToDto(existing);
        }

        if (normalizedEmail is not null &&
            !string.IsNullOrWhiteSpace(legacyDataOwnerEmail) &&
            string.Equals(normalizedEmail, legacyDataOwnerEmail.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            var legacyLearner = await db.Learners.FindAsync([LegacyLearnerId], cancellationToken);
            if (legacyLearner is not null && string.IsNullOrWhiteSpace(legacyLearner.GoogleSubject))
            {
                legacyLearner.GoogleSubject = normalizedSubject;
                legacyLearner.GoogleEmail = normalizedEmail;
                try
                {
                    await db.SaveChangesAsync(cancellationToken);
                }
                catch (DbUpdateException)
                {
                    db.Entry(legacyLearner).State = EntityState.Detached;
                    var concurrent = await db.Learners.SingleOrDefaultAsync(
                        x => x.GoogleSubject == normalizedSubject,
                        cancellationToken);
                    if (concurrent is null) throw;
                    return ToDto(concurrent);
                }

                return ToDto(legacyLearner);
            }
        }

        var learner = new Learner
        {
            GoogleSubject = normalizedSubject,
            GoogleEmail = normalizedEmail,
            DisplayName = normalizedEmail ?? "Learner"
        };
        db.Learners.Add(learner);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            db.Entry(learner).State = EntityState.Detached;
            var concurrent = await db.Learners.SingleOrDefaultAsync(
                x => x.GoogleSubject == normalizedSubject,
                cancellationToken);
            if (concurrent is null) throw;
            return ToDto(concurrent);
        }

        return ToDto(learner);
    }

    private static GoogleWorkspaceDto ToDto(Learner learner)
        => new(learner.Id, learner.GoogleSubject!, learner.GoogleEmail, learner.DisplayName);
}
