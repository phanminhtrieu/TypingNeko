using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using TypingNeko.Application.Contracts;
using TypingNeko.Domain.Entities;
using TypingNeko.Domain.Enums;
using TypingNeko.Domain.Services;
using TypingNeko.Infrastructure.Persistence;

namespace TypingNeko.Application.Services;

public sealed class DailyPracticeService(TypingNekoDbContext db, DailyPracticeCalendar calendar)
{
	private const int DailyWordLimit = 25;

	public async Task<DailyPracticeScheduleDto> GetScheduleAsync(
		Guid learnerId,
		string groupId,
		DateOnly weekStart,
		DateOnly selectedDate,
		string? timeZoneId,
		CancellationToken cancellationToken = default)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(groupId);
		var monday = DailyPracticeCalendar.MondayOf(weekStart);
		var dates = DailyPracticeCalendar.GetWeek(monday);
		if (!dates.Contains(selectedDate)) selectedDate = dates[0];

		var (today, resolvedZoneId) = calendar.GetLocalToday(timeZoneId);
		var assignments = await db.DailyPracticeAssignments
			.AsNoTracking()
			.Include(x => x.Words)
			.Include(x => x.Sessions)
			.Where(x => x.LearnerId == learnerId && x.GroupId == groupId && x.PracticeDate >= monday && x.PracticeDate <= monday.AddDays(6))
			.ToListAsync(cancellationToken);

		var days = new List<DailyPracticeDayDto>();
		foreach (var date in dates)
		{
			var assignment = assignments.SingleOrDefault(x => x.PracticeDate == date);
			var wordCount = assignment?.Words.Count ?? await CountExactAnnotationsAsync(learnerId, groupId, date, resolvedZoneId, cancellationToken);
			days.Add(new DailyPracticeDayDto(
				date,
				date == today,
				date > today,
				wordCount > 0,
				assignment?.Sessions.Any(x => x.Status == SessionStatus.Completed) == true,
				wordCount,
				assignment?.Id));
		}

		return new DailyPracticeScheduleDto(groupId, monday, today, selectedDate, resolvedZoneId, days);
	}

	public async Task<DailyPracticeSectionDto?> GetSectionAsync(
		Guid learnerId,
		string groupId,
		DateOnly practiceDate,
		string? timeZoneId,
		CancellationToken cancellationToken = default)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(groupId);
		calendar.EnsureNotFuture(practiceDate, timeZoneId);
		var assignment = await GetOrCreateAssignmentAsync(learnerId, groupId, practiceDate, timeZoneId, cancellationToken);
		return assignment is null ? null : ToSection(assignment);
	}

	public async Task<DailyPracticeStartDto?> StartAsync(
		Guid learnerId,
		string groupId,
		DateOnly practiceDate,
		string? timeZoneId,
		CancellationToken cancellationToken = default)
	{
		calendar.EnsureNotFuture(practiceDate, timeZoneId);
		var assignment = await GetOrCreateAssignmentAsync(learnerId, groupId, practiceDate, timeZoneId, cancellationToken);
		return assignment is null ? null : await StartAssignmentAsync(learnerId, assignment.Id, timeZoneId, cancellationToken);
	}

	public async Task<DailyPracticeStartDto> StartAssignmentAsync(
		Guid learnerId,
		Guid assignmentId,
		string? timeZoneId,
		CancellationToken cancellationToken = default)
	{
		var assignment = await db.DailyPracticeAssignments
			.AsNoTracking()
			.Include(x => x.Words)
			.SingleOrDefaultAsync(x => x.Id == assignmentId && x.LearnerId == learnerId, cancellationToken)
			?? throw new InvalidOperationException("Daily practice section was not found.");
		calendar.EnsureNotFuture(assignment.PracticeDate, timeZoneId);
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

		return new DailyPracticeStartDto(session.Id, assignment.Id, assignment.GroupId, ToVocabulary(assignment), session.Status == SessionStatus.Active);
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

		return new DailyPracticeStartDto(session.Id, assignment.Id, assignment.GroupId, ToVocabulary(assignment));
	}

	private async Task<DailyPracticeAssignment?> GetOrCreateAssignmentAsync(
		Guid learnerId,
		string groupId,
		DateOnly practiceDate,
		string? timeZoneId,
		CancellationToken cancellationToken)
	{
		var existing = await db.DailyPracticeAssignments
			.AsNoTracking()
			.Include(x => x.Words)
			.Include(x => x.Sessions)
			.SingleOrDefaultAsync(x => x.LearnerId == learnerId && x.GroupId == groupId && x.PracticeDate == practiceDate, cancellationToken);
		if (existing is not null) return existing;

		var resolved = calendar.GetUtcDateRange(practiceDate, timeZoneId);
		var learner = await db.Learners.AsNoTracking().SingleOrDefaultAsync(x => x.Id == learnerId, cancellationToken);
		var eligibleTags = DeserializeTags(learner?.VocabularyTagsJson);
		var candidates = await db.HypothesisAnnotations
			.AsNoTracking()
			.Where(x => x.LearnerId == learnerId && x.GroupId == groupId)
			.ToListAsync(cancellationToken);
		candidates = candidates
			.Where(x => x.CreatedAtUtc.HasValue && x.CreatedAtUtc.Value >= resolved.StartUtc && x.CreatedAtUtc.Value < resolved.EndUtc)
			.ToList();

		var eligible = candidates
			.Where(x => !string.IsNullOrWhiteSpace(x.HighlightText) && IsTagEligible(x.TagsJson, eligibleTags))
			.OrderBy(x => x.CreatedAtUtc)
			.ThenBy(x => x.Id, StringComparer.Ordinal)
			.ToList();
		if (eligible.Count == 0)
		{
			var hasSourceAnnotations = await db.HypothesisAnnotations
				.AnyAsync(x => x.LearnerId == learnerId && x.GroupId == groupId, cancellationToken);
			if (hasSourceAnnotations) return null;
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
				.SingleOrDefaultAsync(x => x.LearnerId == learnerId && x.GroupId == groupId && x.PracticeDate == practiceDate, cancellationToken);
			if (concurrent is null) throw;
			return concurrent;
		}
	}

	private async Task<int> CountExactAnnotationsAsync(Guid learnerId, string groupId, DateOnly date, string timeZoneId, CancellationToken cancellationToken)
	{
		var hasSourceAnnotations = await db.HypothesisAnnotations
			.AnyAsync(x => x.LearnerId == learnerId && x.GroupId == groupId, cancellationToken);
		if (!hasSourceAnnotations)
			return await db.VocabularyEntries.CountAsync(x => x.LearnerId == learnerId && x.GroupId == groupId && x.IsActive, cancellationToken);

		var range = calendar.GetUtcDateRange(date, timeZoneId);
		var learner = await db.Learners.AsNoTracking().SingleOrDefaultAsync(x => x.Id == learnerId, cancellationToken);
		var eligibleTags = DeserializeTags(learner?.VocabularyTagsJson);
		var annotations = await db.HypothesisAnnotations
			.AsNoTracking()
			.Where(x => x.LearnerId == learnerId && x.GroupId == groupId)
			.ToListAsync(cancellationToken);
		annotations = annotations
			.Where(x => x.CreatedAtUtc.HasValue && x.CreatedAtUtc.Value >= range.StartUtc && x.CreatedAtUtc.Value < range.EndUtc)
			.ToList();
		return annotations.Count(x => !string.IsNullOrWhiteSpace(x.HighlightText) && IsTagEligible(x.TagsJson, eligibleTags));
	}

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

	private static DailyPracticeSectionDto ToSection(DailyPracticeAssignment assignment)
		=> new(assignment.Id, assignment.PracticeDate, assignment.Words.Count,
			assignment.Sessions.Any(x => x.Status == SessionStatus.Completed), ToVocabulary(assignment));

	private static IReadOnlyList<VocabularyDto> ToVocabulary(DailyPracticeAssignment assignment)
		=> assignment.Words.OrderBy(x => x.Ordinal)
			.Select(x => new VocabularyDto(x.Id, x.DisplayTextSnapshot, true, null, x.SourceAnnotationId, false, assignment.GroupId))
			.ToArray();
}
