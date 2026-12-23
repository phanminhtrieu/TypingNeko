using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text;
using TypingNeko.Application.Contracts;
using TypingNeko.Domain.Entities;
using TypingNeko.Domain.Enums;
using TypingNeko.Domain.Services;
using TypingNeko.Infrastructure.Persistence;

namespace TypingNeko.Application.Services;

public sealed class DailyPracticeService(TypingNekoDbContext db, DailyPracticeCalendar calendar)
{
	private const int DailyWordLimit = 25;
	private const string LegacyTagSelectionKey = "legacy";
	private sealed record TagSelection(string Key, IReadOnlyList<string> Tags, HashSet<string> EligibleTags, bool IsAllConfigured);

	public async Task<DailyPracticeScheduleDto> GetScheduleAsync(
		Guid learnerId,
		string groupId,
		DateOnly weekStart,
		DateOnly selectedDate,
		string? timeZoneId,
		CancellationToken cancellationToken = default,
		IReadOnlyCollection<string>? selectedTags = null)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(groupId);
		var tagSelection = await ResolveTagSelectionAsync(learnerId, selectedTags, cancellationToken);
		var monday = DailyPracticeCalendar.MondayOf(weekStart);
		var dates = DailyPracticeCalendar.GetWeek(monday);
		if (!dates.Contains(selectedDate)) selectedDate = dates[0];

		var (today, resolvedZoneId) = calendar.GetLocalToday(timeZoneId);
		var assignments = await db.DailyPracticeAssignments
			.AsNoTracking()
			.Include(x => x.Words)
			.Include(x => x.Sessions)
			.Where(x => x.LearnerId == learnerId && x.GroupId == groupId && x.PracticeDate >= monday && x.PracticeDate <= monday.AddDays(6)
				&& (x.TagSelectionKey == tagSelection.Key || (tagSelection.IsAllConfigured && x.TagSelectionKey == LegacyTagSelectionKey)))
			.ToListAsync(cancellationToken);

		var days = new List<DailyPracticeDayDto>();
		foreach (var date in dates)
		{
			var assignment = assignments.FirstOrDefault(x => x.PracticeDate == date && x.TagSelectionKey == tagSelection.Key)
				?? (tagSelection.IsAllConfigured ? assignments.FirstOrDefault(x => x.PracticeDate == date && x.TagSelectionKey == LegacyTagSelectionKey) : null);
			var wordCount = assignment is not null && assignment.Sessions.Any()
				? assignment.Words.Count
				: await CountExactAnnotationsAsync(learnerId, groupId, date, resolvedZoneId, tagSelection.EligibleTags, tagSelection.IsAllConfigured, cancellationToken);
			days.Add(new DailyPracticeDayDto(
				date,
				date == today,
				date > today,
				wordCount > 0,
				assignment?.Sessions.Any(x => x.Status == SessionStatus.Completed) == true,
				wordCount,
				assignment?.Id));
		}

		return new DailyPracticeScheduleDto(groupId, monday, today, selectedDate, resolvedZoneId, days, tagSelection.Key, tagSelection.Tags);
	}

	public async Task<DailyPracticeSectionDto?> GetSectionAsync(
		Guid learnerId,
		string groupId,
		DateOnly practiceDate,
		string? timeZoneId,
		CancellationToken cancellationToken = default,
		IReadOnlyCollection<string>? selectedTags = null)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(groupId);
		calendar.EnsureNotFuture(practiceDate, timeZoneId);
		var tagSelection = await ResolveTagSelectionAsync(learnerId, selectedTags, cancellationToken);
		var assignment = await GetOrCreateAssignmentAsync(learnerId, groupId, practiceDate, timeZoneId, tagSelection, cancellationToken);
		return assignment is null ? null : ToSection(assignment, tagSelection.Tags);
	}

	public async Task<DailyPracticeStartDto?> StartAsync(
		Guid learnerId,
		string groupId,
		DateOnly practiceDate,
		string? timeZoneId,
		CancellationToken cancellationToken = default,
		IReadOnlyCollection<string>? selectedTags = null)
	{
		calendar.EnsureNotFuture(practiceDate, timeZoneId);
		var tagSelection = await ResolveTagSelectionAsync(learnerId, selectedTags, cancellationToken);
		var assignment = await GetOrCreateAssignmentAsync(learnerId, groupId, practiceDate, timeZoneId, tagSelection, cancellationToken);
		return assignment is null ? null : await StartAssignmentAsync(learnerId, assignment.Id, timeZoneId, cancellationToken, tagSelection.Tags);
	}

	public async Task<DailyPracticeStartDto> StartAssignmentAsync(
		Guid learnerId,
		Guid assignmentId,
		string? timeZoneId,
		CancellationToken cancellationToken = default,
		IReadOnlyCollection<string>? selectedTags = null)
	{
		var assignment = await db.DailyPracticeAssignments
			.AsNoTracking()
			.Include(x => x.Words)
			.SingleOrDefaultAsync(x => x.Id == assignmentId && x.LearnerId == learnerId, cancellationToken)
			?? throw new InvalidOperationException("Daily practice section was not found.");
		calendar.EnsureNotFuture(assignment.PracticeDate, timeZoneId);

		var tagSelection = assignment.TagSelectionKey == LegacyTagSelectionKey
			? await ResolveTagSelectionAsync(learnerId, selectedTags, cancellationToken)
			: await ResolveTagSelectionAsync(learnerId, DeserializeStoredTags(assignment.SelectedTagsJson), cancellationToken, validateSelection: false);
		if (assignment.Words.Count == 0)
			throw new InvalidOperationException("This date does not have a practice section.");

		var session = new PracticeSession
		{
			LearnerId = learnerId,
			GroupId = assignment.GroupId,
			DailyPracticeAssignmentId = assignment.Id,
			StartedAtUtc = DateTimeOffset.UtcNow,
			Status = SessionStatus.Active
		};
		db.PracticeSessions.Add(session);
		await db.SaveChangesAsync(cancellationToken);

		return new DailyPracticeStartDto(session.Id, assignment.Id, assignment.GroupId, ToVocabulary(assignment), true, assignment.TagSelectionKey, tagSelection.Tags);
	}

	public async Task<DailyPracticeStartDto> LoadSessionAsync(
		Guid learnerId,
		Guid sessionId,
		string? timeZoneId,
		CancellationToken cancellationToken = default)
	{
		var session = await db.PracticeSessions
			.AsNoTracking()
			.Include(x => x.DailyPracticeAssignment!)
				.ThenInclude(x => x.Words)
			.SingleOrDefaultAsync(x => x.Id == sessionId && x.LearnerId == learnerId, cancellationToken)
			?? throw new InvalidOperationException("Practice session was not found.");
		var assignment = session.DailyPracticeAssignment
			?? throw new InvalidOperationException("This is not a daily practice session.");
		calendar.EnsureNotFuture(assignment.PracticeDate, timeZoneId);
		if (assignment.Words.Count == 0)
			throw new InvalidOperationException("This daily practice section is empty.");

		var selectedTags = assignment.TagSelectionKey == LegacyTagSelectionKey
			? (IReadOnlyList<string>)[]
			: DeserializeStoredTags(assignment.SelectedTagsJson);
		return new DailyPracticeStartDto(session.Id, assignment.Id, assignment.GroupId, ToVocabulary(assignment), true, assignment.TagSelectionKey, selectedTags);
	}

	private async Task<DailyPracticeAssignment?> GetOrCreateAssignmentAsync(
		Guid learnerId,
		string groupId,
		DateOnly practiceDate,
		string? timeZoneId,
		TagSelection tagSelection,
		CancellationToken cancellationToken)
	{
		var existing = await db.DailyPracticeAssignments
			.AsNoTracking()
			.Include(x => x.Words)
			.Include(x => x.Sessions)
			.SingleOrDefaultAsync(x => x.LearnerId == learnerId && x.GroupId == groupId && x.PracticeDate == practiceDate && x.TagSelectionKey == tagSelection.Key, cancellationToken);
		if (existing is null && tagSelection.IsAllConfigured)
		{
			existing = await db.DailyPracticeAssignments
				.AsNoTracking()
				.Include(x => x.Words)
				.Include(x => x.Sessions)
				.SingleOrDefaultAsync(x => x.LearnerId == learnerId && x.GroupId == groupId && x.PracticeDate == practiceDate && x.TagSelectionKey == LegacyTagSelectionKey, cancellationToken);
		}
		if (existing is not null)
		{
			var reconciledRange = calendar.GetUtcDateRange(practiceDate, timeZoneId);
			var hasSourceAnnotations = await db.HypothesisAnnotations
				.AnyAsync(x => x.LearnerId == learnerId && x.GroupId == groupId, cancellationToken);
			if (!hasSourceAnnotations)
			{
				return existing;
			}

			var annotations = await db.HypothesisAnnotations
				.AsNoTracking()
				.Where(x => x.LearnerId == learnerId && x.GroupId == groupId)
				.ToListAsync(cancellationToken);
			var eligibleAnnotations = annotations
				.Where(x => x.CreatedAtUtc.HasValue && x.CreatedAtUtc.Value >= reconciledRange.StartUtc && x.CreatedAtUtc.Value < reconciledRange.EndUtc)
				.Where(x => !string.IsNullOrWhiteSpace(x.HighlightText) && IsTagEligible(x.TagsJson, tagSelection.EligibleTags))
				.OrderBy(x => x.CreatedAtUtc)
				.ThenBy(x => x.Id, StringComparer.Ordinal)
				.ToList();
			var eligibleIds = eligibleAnnotations.Select(x => x.Id).ToArray();
			var existingIds = existing.Words
				.OrderBy(x => x.Ordinal)
				.Select(x => x.SourceAnnotationId)
				.ToArray();

			if (!existingIds.SequenceEqual(eligibleIds, StringComparer.Ordinal))
			{
				var tracked = await db.DailyPracticeAssignments
					.Include(x => x.Words)
					.SingleAsync(x => x.Id == existing.Id, cancellationToken);
				var reconciledNormalizedIds = await db.VocabularyEntries
					.AsNoTracking()
					.Where(x => x.LearnerId == learnerId && x.GroupId == groupId && x.IsActive)
					.ToDictionaryAsync(x => TypingRules.Normalize(x.DisplayText), x => x.Id, cancellationToken);

				await db.DailyPracticeAssignmentWords
					.Where(x => x.AssignmentId == tracked.Id)
					.ExecuteDeleteAsync(cancellationToken);
				for (var ordinal = 0; ordinal < eligibleAnnotations.Count; ordinal++)
				{
					var annotation = eligibleAnnotations[ordinal];
					reconciledNormalizedIds.TryGetValue(TypingRules.Normalize(annotation.HighlightText.Trim()), out var vocabularyId);
					db.DailyPracticeAssignmentWords.Add(new DailyPracticeAssignmentWord
					{
						AssignmentId = tracked.Id,
						SourceAnnotationId = annotation.Id,
						VocabularyEntryId = vocabularyId == Guid.Empty ? null : vocabularyId,
						Ordinal = ordinal,
						DisplayTextSnapshot = annotation.HighlightText.Trim()
					});
				}
				await db.SaveChangesAsync(cancellationToken);
				return await db.DailyPracticeAssignments
					.AsNoTracking()
					.Include(x => x.Words)
					.Include(x => x.Sessions)
					.SingleAsync(x => x.Id == tracked.Id, cancellationToken);
			}

			return existing;
		}

		var resolved = calendar.GetUtcDateRange(practiceDate, timeZoneId);
		var candidates = await db.HypothesisAnnotations
			.AsNoTracking()
			.Where(x => x.LearnerId == learnerId && x.GroupId == groupId)
			.ToListAsync(cancellationToken);
		candidates = candidates
			.Where(x => x.CreatedAtUtc.HasValue && x.CreatedAtUtc.Value >= resolved.StartUtc && x.CreatedAtUtc.Value < resolved.EndUtc)
			.ToList();

		var eligible = candidates
			.Where(x => !string.IsNullOrWhiteSpace(x.HighlightText) && IsTagEligible(x.TagsJson, tagSelection.EligibleTags))
			.OrderBy(x => x.CreatedAtUtc)
			.ThenBy(x => x.Id, StringComparer.Ordinal)
			.ToList();
		if (eligible.Count == 0)
		{
			var hasSourceAnnotations = await db.HypothesisAnnotations
				.AnyAsync(x => x.LearnerId == learnerId && x.GroupId == groupId, cancellationToken);
			if (hasSourceAnnotations || !tagSelection.IsAllConfigured) return null;
			var legacyEntries = await db.VocabularyEntries
				.AsNoTracking()
				.Where(x => x.LearnerId == learnerId && x.GroupId == groupId && x.IsActive)
				.OrderBy(x => x.Id)
				.ToListAsync(cancellationToken);
			eligible = legacyEntries.Select((entry, ordinal) => new HypothesisAnnotation
			{
				Id = $"legacy-vocabulary-{entry.Id}",
				LearnerId = learnerId,
				GroupId = groupId,
				HighlightText = entry.DisplayText,
				TagsJson = "[]"
			}).Cast<HypothesisAnnotation>().ToList();
			if (eligible.Count == 0) return null;
		}

		var normalizedIds = await db.VocabularyEntries
			.AsNoTracking()
			.Where(x => x.LearnerId == learnerId && x.GroupId == groupId && x.IsActive)
			.ToDictionaryAsync(x => TypingRules.Normalize(x.DisplayText), x => x.Id, cancellationToken);

		var assignment = new DailyPracticeAssignment
		{
			LearnerId = learnerId,
			GroupId = groupId,
			PracticeDate = practiceDate,
			TimeZoneId = resolved.TimeZoneId,
			TagSelectionKey = tagSelection.Key,
			SelectedTagsJson = JsonSerializer.Serialize(tagSelection.Tags),
			CreatedAtUtc = DateTimeOffset.UtcNow
		};
		assignment.Words = eligible.Select((annotation, ordinal) =>
		{
			normalizedIds.TryGetValue(TypingRules.Normalize(annotation.HighlightText.Trim()), out var vocabularyId);
			return new DailyPracticeAssignmentWord
			{
				SourceAnnotationId = annotation.Id,
				VocabularyEntryId = vocabularyId == Guid.Empty ? null : vocabularyId,
				Ordinal = ordinal,
				DisplayTextSnapshot = annotation.HighlightText.Trim()
			};
		}).ToList();

		db.DailyPracticeAssignments.Add(assignment);
		try
		{
			await db.SaveChangesAsync(cancellationToken);
			return assignment;
		}
		catch (DbUpdateException)
		{
			db.Entry(assignment).State = EntityState.Detached;
			foreach (var word in assignment.Words) db.Entry(word).State = EntityState.Detached;
			var concurrent = await db.DailyPracticeAssignments
				.AsNoTracking()
				.Include(x => x.Words)
				.Include(x => x.Sessions)
				.SingleOrDefaultAsync(x => x.LearnerId == learnerId && x.GroupId == groupId && x.PracticeDate == practiceDate && x.TagSelectionKey == tagSelection.Key, cancellationToken);
			if (concurrent is null) throw;
			return concurrent;
		}
	}

	private async Task<int> CountExactAnnotationsAsync(
		Guid learnerId,
		string groupId,
		DateOnly date,
		string timeZoneId,
		IReadOnlySet<string> eligibleTags,
		bool allowLegacyFallback,
		CancellationToken cancellationToken)
	{
		var hasSourceAnnotations = await db.HypothesisAnnotations
			.AnyAsync(x => x.LearnerId == learnerId && x.GroupId == groupId, cancellationToken);
		if (!hasSourceAnnotations)
			return allowLegacyFallback
				? await db.VocabularyEntries.CountAsync(x => x.LearnerId == learnerId && x.GroupId == groupId && x.IsActive, cancellationToken)
				: 0;

		var range = calendar.GetUtcDateRange(date, timeZoneId);
		var annotations = await db.HypothesisAnnotations
			.AsNoTracking()
			.Where(x => x.LearnerId == learnerId && x.GroupId == groupId)
			.ToListAsync(cancellationToken);
		annotations = annotations
			.Where(x => x.CreatedAtUtc.HasValue && x.CreatedAtUtc.Value >= range.StartUtc && x.CreatedAtUtc.Value < range.EndUtc)
			.ToList();
		return annotations.Count(x => !string.IsNullOrWhiteSpace(x.HighlightText) && IsTagEligible(x.TagsJson, eligibleTags));
	}

	private async Task<TagSelection> ResolveTagSelectionAsync(
		Guid learnerId,
		IReadOnlyCollection<string>? selectedTags,
		CancellationToken cancellationToken,
		bool validateSelection = true)
	{
		var learner = await db.Learners.AsNoTracking().SingleOrDefaultAsync(x => x.Id == learnerId, cancellationToken);
		var configured = DeserializeTags(learner?.VocabularyTagsJson);
		var configuredNames = configured.ToDictionary(NormalizeTag, tag => tag, StringComparer.Ordinal);
		IReadOnlyList<string> normalized;
		if (selectedTags is null)
		{
			normalized = configuredNames.Values.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ThenBy(x => x, StringComparer.Ordinal).ToArray();
		}
		else
		{
			var requested = selectedTags.Select(x => x?.Trim()).ToArray();
			if (requested.Length == 0 || requested.Any(string.IsNullOrWhiteSpace))
				throw new InvalidOperationException("Select at least one configured tag for daily practice.");

			var selected = new Dictionary<string, string>(StringComparer.Ordinal);
			foreach (var tag in requested!)
			{
				var key = NormalizeTag(tag!);
				if (!configuredNames.TryGetValue(key, out var configuredTag))
				{
					if (validateSelection) throw new InvalidOperationException("One or more selected tags are no longer configured.");
					configuredTag = tag!;
				}
				selected.TryAdd(key, configuredTag);
			}
			normalized = selected.Values.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ThenBy(x => x, StringComparer.Ordinal).ToArray();
		}

		var eligible = new HashSet<string>(normalized, StringComparer.OrdinalIgnoreCase);
		var canonical = JsonSerializer.Serialize(normalized.Select(NormalizeTag).OrderBy(x => x, StringComparer.Ordinal).ToArray());
		var keyHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
		return new TagSelection(keyHash, normalized, eligible, eligible.SetEquals(configured));
	}

	private static string NormalizeTag(string tag) => tag.Trim().ToUpperInvariant();

	private static IReadOnlyList<string> DeserializeStoredTags(string json)
		=> JsonSerializer.Deserialize<List<string>>(json) ?? [];

	public async Task<int> CountUnknownCreationTimestampsAsync(
		Guid learnerId,
		string groupId,
		CancellationToken cancellationToken = default)
		=> await db.HypothesisAnnotations.CountAsync(
			x => x.LearnerId == learnerId && x.GroupId == groupId && x.CreatedAtUtc == null,
			cancellationToken);

	private static HashSet<string> DeserializeTags(string? json)
	{
		if (string.IsNullOrWhiteSpace(json)) return new HashSet<string>(["vocab"], StringComparer.OrdinalIgnoreCase);
		try
		{
			var tags = JsonSerializer.Deserialize<List<string>>(json);
			return tags is null || tags.Count == 0
				? new HashSet<string>(["vocab"], StringComparer.OrdinalIgnoreCase)
				: new HashSet<string>(tags.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()), StringComparer.OrdinalIgnoreCase);
		}
		catch (JsonException)
		{
			return new HashSet<string>(["vocab"], StringComparer.OrdinalIgnoreCase);
		}
	}

	private static bool IsTagEligible(string tagsJson, IReadOnlySet<string> eligibleTags)
	{
		try
		{
			var tags = JsonSerializer.Deserialize<List<string>>(tagsJson) ?? [];
			if (tags.Count == 0) return false;
			return tags.Any(tag => eligibleTags.Contains(tag.Trim()));
		}
		catch (JsonException)
		{
			return false;
		}
	}

	private static DailyPracticeSectionDto ToSection(DailyPracticeAssignment assignment, IReadOnlyList<string> selectedTags)
		=> new(assignment.Id, assignment.PracticeDate, assignment.Words.Count,
			assignment.Sessions.Any(x => x.Status == SessionStatus.Completed), ToVocabulary(assignment), assignment.TagSelectionKey, selectedTags);

	private static IReadOnlyList<VocabularyDto> ToVocabulary(DailyPracticeAssignment assignment)
		=> assignment.Words.OrderBy(x => x.Ordinal)
			.Select(x => new VocabularyDto(x.Id, x.DisplayTextSnapshot, true, null, x.SourceAnnotationId, false, assignment.GroupId))
			.ToArray();
}
