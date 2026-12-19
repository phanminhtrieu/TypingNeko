# Research: Daily Practice Mode

**Date**: 2026-12-20  
**Input**: [spec.md](spec.md)

## Existing Project Findings

- The application is C#/.NET 10, ASP.NET Core Blazor Interactive Server, organized into App, Application, Domain, and Infrastructure projects. SQLite is the local/default provider and PostgreSQL is enabled by configuration; provider migrations live in separate assemblies.
- Practice is currently room-scoped via `groupId`. The `/typing` page loads active vocabulary for one room and randomly chooses up to the selected count (default 25). The session stores learner, room, timestamps, status, and totals; it does not persist its complete word list.
- There is no existing per-day section assignment or learner timezone field. Practice timestamps are UTC; converting them on the server does not establish a browser-local calendar date.
- Hypothesis response mapping currently exposes `updated` but not `created`; local `HypothesisAnnotation` persists update/observation instants only. Neither vocabulary `FirstImportedAtUtc` nor annotation `UpdatedAtUtc` can stand in for annotation creation time.
- Application tests use xUnit and SQLite in-memory; component tests use bUnit. Existing practice-service behavior enforces learner and room ownership.
- The constitution file contains template placeholders rather than ratified rules. No project-specific constitution gate can be inferred.

## Decisions

### Decision: Preserve Hypothesis annotation creation timestamps and derive section membership from exact local dates

**Rationale**: User clarification says each date includes all eligible annotations created that exact date (e.g. 23 annotations created on December 11 gives that day 23 words) and there is no 25-word cap. Map Hypothesis `created` into a nullable UTC timestamp on the local annotation record. Resolve the selected date as a half-open interval `[local midnight, next local midnight)` converted to UTC with the browser's IANA timezone; do not use UTC date truncation or add 24 hours, because a local date can be shorter/longer at DST transitions. Filter annotations by learner, selected room, qualifying vocabulary tags/content, and `CreatedAtUtc` within that interval.

**Alternatives considered**:
- Use `UpdatedAtUtc` or vocabulary `FirstImportedAtUtc`: rejected because edits/import timing do not represent annotation creation and can move or misdate annotations.
- Use a live-only query: rejected because later sync/edit changes would change the words of a previously practiced day and its completion state.

### Decision: Snapshot all qualifying annotations per learner, room, and local date with no cap

**Rationale**: A unique `(LearnerId, GroupId, PracticeDate)` assignment and ordered assignment-word rows ensure repeat visits and retries use the same set. Each assignment word stores the source annotation ID and immutable display-text snapshot, in addition to vocabulary identity where available. Duplicate annotations remain distinct entries because the user specified an annotation count as the day’s word count; repeated identical text is not silently collapsed at the daily section level. Persist all qualifying results without randomization/truncation. Do not create an empty assignment when a date has no eligible annotations.

**Alternatives considered**:
- Reuse room vocabulary rows alone: rejected because normalized-text deduplication can collapse multiple annotations and vocabulary rows do not preserve annotation creation dates.
- Keep 25-entry limit: rejected by explicit clarification.

### Decision: Treat a date as completed when any linked daily session completes

**Rationale**: The existing typing UI completes a session after the selected word sequence is finished. A completed linked session therefore represents successful completion of the day's assigned section. Repeated sessions remain allowed; completion stays visible once achieved. Incomplete/abandoned sessions do not mark a day complete.

The service must not trust a client completion callback alone: a linked daily session is complete only after every assigned word has a successful attempt. Correctness for daily attempts is checked against the assignment's stored text snapshot, not mutable current vocabulary text.

**Alternatives considered**:
- Completion on first attempt/session start: rejected because it would incorrectly mark a learner's unfinished practice complete.
- Store a separate mutable completion flag: rejected because it duplicates information derivable from linked completed sessions and can drift.

### Decision: Use the browser's IANA timezone for section bounds and server-validated future-day eligibility

**Rationale**: Blazor Interactive Server executes server-side, so server `DateTime.Now`/`ToLocalTime()` is not reliably the browser's local day. The page obtains the browser timezone identifier and passes it with schedule/start operations. The service resolves consecutive local midnights into UTC interval bounds and calculates current local date server-side before accepting selected dates. Persist assignment date as `DateOnly`/SQL `date`, and pin the timezone identifier to an assignment so repeated visits preserve the same annotation set if browser timezone changes later. Invalid/unavailable timezone IDs fall back to UTC and are reported in the schedule response.

**Alternatives considered**:
- Use UTC date: rejected because it violates the spec's local-day rule around timezone boundaries.
- Trust only a browser-supplied date: rejected because client values can be stale or tampered with and cannot be checked against server time.
- Add a user-managed timezone setting: deferred because the product does not request timezone configuration; browser timezone is the current local context.

### Decision: Do not invent creation dates for legacy annotations

**Rationale**: Existing rows have only update and observation times, neither of which reliably identifies creation. Keep the new source creation timestamp nullable. A past date with legacy annotations whose remote creation timestamp is unavailable cannot claim those entries as date-qualified; the UI explains that a sync is needed to refresh source metadata. Never use `UpdatedAtUtc` or import time as a fallback.

**Alternatives considered**:
- Backfill from update/import timestamps: rejected because it gives users false date assignments.
- Guess dates from session history: rejected because sessions do not retain all annotation identity or timestamp provenance.

### Decision: Keep week-navigation state in Blazor route/query state

**Rationale**: The current arrows update component state, then await a JavaScript `history.replaceState` call before loading the schedule. That call does not notify Blazor `NavigationManager`; if interop fails, loading is skipped, while repeated loads may race and let stale results overwrite the latest week. Use `NavigationManager.NavigateTo(url, replace: true)` to keep query-bound parameters synchronized and let parameter changes trigger schedule loading. Protect overlapping schedule requests with a monotonically increasing request ID/cancellation token.

**Alternatives considered**:
- Keep `history.replaceState` and manual reload: rejected because route state and component parameters can diverge, JS failure blocks data refresh, and browser navigation history is inconsistent.
- Force a full page load on each arrow: rejected because it is unnecessarily disruptive and slower.

### Decision: Keep Daily as a new route and retain the existing room mode

**Rationale**: Existing room practice remains independently useful. A `/daily` page can use the current room chooser semantics when no `groupId` is supplied and render the weekly strip once a room is selected. Dashboard room cards provide direct Daily entry; the room ID remains explicit throughout navigation and data access.

**Alternatives considered**:
- Replace `/typing`: rejected because the spec explicitly preserves room mode.
- Generalize room and daily modes into a new routing framework: rejected as unnecessary for one additive flow.

### Decision: Update both EF migration histories and test both runtime paths

**Rationale**: The same EF model runs on SQLite and PostgreSQL, but each provider has its own migration assembly and snapshot. Both must evolve with the entity model; retain legacy session rows by making the assignment reference nullable. The existing implementation may have created random/capped daily assignments that do not meet the new exact-date rule. A follow-up migration must retire those invalid assignment snapshots and clear their nullable session links while preserving sessions and attempts as ordinary history; never relabel the old random words as annotation-date sections.

**Alternatives considered**:
- SQLite-only migration: rejected because configured PostgreSQL deployments would have a model/schema mismatch.
- Preserve capped random assignments as authoritative date sections: rejected because they have no annotation identity/date provenance and contradict the clarification. Preserve their session/attempt history, but detach those sessions from daily assignments.

## Design Notes / Scope Alignment

- Code inspection showed the original spec assumption that per-day assignments already existed was false and Hypothesis creation timestamps were not stored. The clarification now requires exact annotation-created dates without a 25-word cap. Add nullable timestamp storage and filter candidate annotations using local-date interval bounds before snapshot creation.
- Existing annotations lack reliable creation instants. Do not backfill from update or first-import timestamps. A user must refresh/sync metadata before old annotations can be accurately included in daily sections.
- Section assignment is created lazily on first eligible date view/start from all currently known eligible annotations in that room/date; persist annotation identity and text snapshots. A later sync must not change an existing section snapshot.
- The visible week is Monday–Sunday. Date arithmetic operates on calendar dates, not elapsed 24-hour periods, so DST transitions do not skip or duplicate days.
- Arrow click navigation must use Blazor navigation state, not direct `history.replaceState`; stale async loads must not overwrite more recent week selections.
- There is no public HTTP API to contract. The user-facing UI behavior is captured in [contracts/daily-mode-ui.md](contracts/daily-mode-ui.md).

## Constitution Check

The repository constitution is an unfilled template, not an active governance document. No additional rules can be applied. The design uses current project boundaries, retains both database providers, and adds focused service/component/migration tests; no unjustified project or dependency is introduced.
