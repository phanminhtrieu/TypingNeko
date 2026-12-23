# Quickstart: Daily Practice Mode

## Prerequisites

- .NET 10 SDK and the repository's configured package sources.
- A configured local SQLite database (default) or PostgreSQL connection.
- An authenticated learner with at least one joined room and eligible Hypothesis annotations whose source `created` timestamp is available.

## Build and test

From the repository root:

1. Run `dotnet test TypingNeko.slnx` to validate all application, component, domain, and migration tests.
2. Run the App project and sign in using the configured development authentication setup.
3. Open the dashboard and choose Daily practice for a room with active words.

The app applies the configured provider's EF migrations on startup. Validate the default SQLite path with the normal local launch. For PostgreSQL, launch with `DATABASE_URL` set to the existing PostgreSQL connection configuration, then verify the `AddDailyPracticeAssignments` migration is present in that provider's migration history. Do not point migration validation at production data.

## Validation scenarios

1. **Exact annotation date:** Create 23 eligible annotations on one source date and additional annotations on adjacent dates; confirm the selected day shows all 23, excludes other dates, and does not cap beyond 25.
2. **Stable section:** Return to the same date, refresh, and start again. Confirm the same ordered annotation identities and text snapshots are presented even after annotations are edited, removed, or retagged.
3. **Future lock:** Browse to next week repeatedly using each arrow. Confirm the visible dates change by seven days per click, the URL remains synchronized, future days are disabled, and service tests reject starts for future local dates.
4. **Exact local bounds:** Test annotations at both local midnights and during a DST-short and DST-long day. Confirm the start boundary is included and next-day midnight is excluded.
5. **Legacy timestamps:** Confirm annotations with unknown source creation time do not appear in a dated section and the user is told to sync; do not infer from edit or first-import times.
6. **Past date and rollover:** Browse backward, select a date with eligible annotations, and verify only that date's entries are assigned. Test month/year week boundaries.
7. **Completion and repeat:** Complete a daily session, return to its week, verify completion state, then start a repeat session and confirm completion remains set.
8. **Isolation and empty day:** Verify assignments and annotations cannot be read across learners/rooms; a date with no eligible annotations shows no-section state without borrowing content or creating an empty session.
9. **Migration providers and compatibility:** Confirm SQLite migration application at startup; validate PostgreSQL migration metadata/application against a disposable database; confirm existing room sessions/attempts remain valid, provisional random daily assignments are detached rather than treated as exact-date sections, and room-mode practice remains unchanged.

See [data-model.md](data-model.md) for assignment constraints and [contracts/daily-mode-ui.md](contracts/daily-mode-ui.md) for interaction states.

## Implementation validation (2026-12-20)

- Focused daily practice tests: 4/4 passed.
- Solution suite: 86/88 tests passed after migration synchronization and environment cleanup.
- Remaining failures: two existing App authentication component assertions redirect instead of returning the test’s expected unauthorized/OK status.
- SQLite and PostgreSQL EF model snapshots now include the daily target identity migration; PostgreSQL application requires a disposable configured database.
