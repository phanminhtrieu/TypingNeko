using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TypingNeko.Domain.Entities;
using TypingNeko.Infrastructure.Persistence;

namespace TypingNeko.Application.Services;

public sealed class VocabularyTagService(TypingNekoDbContext db)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private const int MaximumTagLength = 100;

    public async Task<IReadOnlyList<string>> GetTagsAsync(Guid learnerId, CancellationToken cancellationToken = default)
    {
        var learner = await GetLearnerAsync(learnerId, cancellationToken);
        var tags = Deserialize(learner.VocabularyTagsJson);
        if (tags is not null) return tags;

        tags = ["vocab"];
        learner.VocabularyTagsJson = JsonSerializer.Serialize(tags, JsonOptions);
        await db.SaveChangesAsync(cancellationToken);
        return tags;
    }

    public async Task<IReadOnlyList<string>> AddAsync(Guid learnerId, string tag, CancellationToken cancellationToken = default)
        => await MutateAsync(learnerId, tags =>
        {
            var normalized = Validate(tag, tags);
            tags.Add(normalized);
            return tags;
        }, cancellationToken);

    public async Task<IReadOnlyList<string>> UpdateAsync(Guid learnerId, int index, string tag, CancellationToken cancellationToken = default)
        => await MutateAsync(learnerId, tags =>
        {
            EnsureIndex(tags, index);
            var normalized = Validate(tag, tags, index);
            tags[index] = normalized;
            return tags;
        }, cancellationToken);

    public async Task<IReadOnlyList<string>> DeleteAsync(Guid learnerId, int index, CancellationToken cancellationToken = default)
        => await MutateAsync(learnerId, tags =>
        {
            EnsureIndex(tags, index);
            tags.RemoveAt(index);
            return tags;
        }, cancellationToken);

    private async Task<IReadOnlyList<string>> MutateAsync(
        Guid learnerId,
        Func<List<string>, List<string>> mutation,
        CancellationToken cancellationToken)
    {
        var learner = await GetLearnerAsync(learnerId, cancellationToken);
        var tags = Deserialize(learner.VocabularyTagsJson) ?? ["vocab"];
        var updated = mutation([.. tags]);
        learner.VocabularyTagsJson = JsonSerializer.Serialize(updated, JsonOptions);
        await db.SaveChangesAsync(cancellationToken);
        return updated;
    }

    private async Task<Learner> GetLearnerAsync(Guid learnerId, CancellationToken cancellationToken)
        => await db.Learners.SingleOrDefaultAsync(x => x.Id == learnerId, cancellationToken)
            ?? throw new InvalidOperationException("The learner workspace was not found.");

    private static List<string>? Deserialize(string? json)
    {
        if (json is null) return null;
        return JsonSerializer.Deserialize<List<string>>(json, JsonOptions)
            ?? throw new InvalidOperationException("Saved vocabulary tags are invalid.");
    }

    private static string Validate(string? tag, IReadOnlyList<string> current, int? editingIndex = null)
    {
        var normalized = tag?.Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new InvalidOperationException("A tag name is required.");
        }
        if (normalized.Length > MaximumTagLength)
        {
            throw new InvalidOperationException($"Tag names may not exceed {MaximumTagLength} characters.");
        }
        if (current.Where((_, index) => index != editingIndex)
            .Any(existing => string.Equals(existing.Trim(), normalized, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException("That tag is already configured.");
        }

        return normalized;
    }

    private static void EnsureIndex(IReadOnlyCollection<string> tags, int index)
    {
        if (index < 0 || index >= tags.Count)
        {
            throw new InvalidOperationException("The selected tag no longer exists.");
        }
    }
}
