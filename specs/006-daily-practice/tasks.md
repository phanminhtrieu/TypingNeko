# Tasks: Daily Practice Mode

**Input**: Design documents from `specs/006-daily-practice/`

**Prerequisites**: [plan.md](plan.md), [spec.md](spec.md), [research.md](research.md), [data-model.md](data-model.md), [contracts/daily-mode-ui.md](contracts/daily-mode-ui.md)

**Tests**: Dedicated test-authoring tasks are included for the clarified date rules and the reported week-arrow defect. The original feature spec did not request TDD, so tests are implementation validation tasks rather than fail-first requirements.

**Organization**: Tasks are grouped by user story after shared setup and foundational prerequisites. The two P1 stories (daily practice and future-day locks) form the MVP. Each task is specific to the exact-date annotation model and correct Blazor navigation behavior.

## Phase 1: Setup

**Purpose**: Establish daily source-date contracts and wire required application services.

- [X] T001 [P] Define schedule, day status, assignment section, daily target, and timezone-aware request/result contracts in `src/TypingNeko.Application/Contracts/DailyPracticeContracts.cs`
- [X] T002 [P] Add Hypothesis creation timestamp to response and local annotation models in `src/TypingNeko.Infrastructure/Hypothesis/HypothesisModels.cs` and `src/TypingNeko.Domain/Entities/HypothesisAnnotation.cs`
- [X] T003 Register daily-practice and timezone/calendar services in `src/TypingNeko.App/Program.cs`

---

## Phase 2: Foundational

**Purpose**: Persist annotation-created dates and immutable annotation-level daily targets in both database providers; define shared date-boundary rules.

- [X] T004 Add nullable `CreatedAtUtc` to stored Hypothesis annotations and pin `TimeZoneId` to daily assignments in `src/TypingNeko.Domain/Entities/HypothesisAnnotation.cs` and `src/TypingNeko.Domain/Entities/DailyPracticeEntities.cs`
- [X] T005 Add `SourceAnnotationId`, optional vocabulary link, and stable target identity to assignment words; add optional `DailyPracticeAssignmentWordId` to practice attempts in `src/TypingNeko.Domain/Entities/DailyPracticeEntities.cs` and `src/TypingNeko.Domain/Entities/PracticeEntities.cs`
- [X] T006 Configure annotation creation timestamp, unique assignment/source-annotation keys, word ordering, timezone, nullable session/attempt links, and indexes in `src/TypingNeko.Infrastructure/Persistence/TypingNekoDbContext.cs`
- [X] T007 Implement IANA timezone resolution, local-to-UTC half-open date interval construction using consecutive midnights, Monday week ranges, and server-side future-date checks in `src/TypingNeko.Application/Services/DailyPracticeCalendar.cs`
- [X] T008 [P] Add SQLite migration for annotation creation timestamps, annotation-level assignment words, pinned timezone, and nullable attempt/session links; detach provisional daily sessions and remove invalid capped-random assignment snapshots while preserving attempts in `src/TypingNeko.Infrastructure/Persistence/Migrations/`
- [X] T009 [P] Add PostgreSQL migration for annotation creation timestamps, annotation-level assignment words, pinned timezone, and nullable attempt/session links; detach provisional daily sessions and remove invalid capped-random assignment snapshots while preserving attempts in `src/TypingNeko.Infrastructure.PostgresMigrations/Migrations/`
- [X] T010 Add a helper that converts a local date and timezone to the half-open UTC interval between consecutive local midnights in `src/TypingNeko.Application/Services/DailyPracticeCalendar.cs`

**Checkpoint**: Creation-time metadata can be stored, exact local-date intervals are defined, and existing session history remains intact across migration.

---

## Phase 3: User Story 1 - Practice Annotations Created on an Available Day (Priority: P1) 🎯 MVP

**Goal**: Show and practice every eligible Hypothesis annotation created on the selected room's exact local date, without a cap or cross-date borrowing.

**Independent Test**: Sync a room containing 23 annotations created on one date plus annotations on adjacent dates; verify exactly the 23 date-matching annotations appear for that day, all can be practiced, and no other dates' annotations are included.

- [X] T011 [US1] Map Hypothesis `created` from API responses into immutable local `CreatedAtUtc` on annotation insert/update, backfilling only when a previously unknown source timestamp arrives, without substituting `updated` or import timestamps in `src/TypingNeko.Application/Services/HypothesisSyncService.cs`
- [X] T012 [US1] Preserve annotations that become tag-ineligible as ineligible source records and ensure tag/highlight eligibility is recalculated from current sync metadata in `src/TypingNeko.Application/Services/HypothesisSyncService.cs`
- [X] T013 [US1] Implement learner/room/date exact annotation query using `CreatedAtUtc >= startUtc && CreatedAtUtc < endUtc`, existing eligibility rules, deterministic order, no cap, and no empty assignment in `src/TypingNeko.Application/Services/DailyPracticeService.cs`
- [X] T014 [US1] Snapshot every matching source annotation ID, display-text value, stable ordinal, and any available vocabulary ID on first access; reuse the existing snapshot on later syncs/visits in `src/TypingNeko.Application/Services/DailyPracticeService.cs`
- [X] T015 [US1] Implement daily session creation, loading, and retry with assignment-word IDs as practice target IDs and no word-count truncation in `src/TypingNeko.Application/Services/DailyPracticeService.cs` and `src/TypingNeko.App/Components/Pages/TypingTest.razor`
- [X] T016 [US1] Update attempt storage, correctness comparison, completion checks, and result aggregation to identify each annotation target independently, including duplicate highlighted text, in `src/TypingNeko.Application/Services/PracticeSessionService.cs`
- [X] T017 [US1] Replace the capped random source-room count summary with exact-date annotation counts and clear empty/missing-creation-time states in `src/TypingNeko.App/Components/Pages/DailyPractice.razor`
- [X] T018 [US1] Add service tests for exact-day matching, inclusive local midnight/exclusive next midnight, >25 annotations, duplicate highlights on separate annotations, room/learner isolation, immutable snapshots, unknown creation timestamps, and empty dates in `tests/TypingNeko.Application.Tests/DailyPracticeTests.cs`

**Checkpoint**: A learner can practice all and only the eligible annotations created on one selected date; old assignments are not mislabeled as exact-date sections.

---

## Phase 4: User Story 3 - Understand Locked Future Days (Priority: P1)

**Goal**: Keep future dates visibly unavailable and enforce the local-date lock on every service start path.

**Independent Test**: Navigate to a later week, verify future dates are disabled, and verify direct service start requests for any date after local today are rejected.

- [X] T019 [US3] Obtain the browser IANA timezone identifier and expose it to the Daily page in `src/TypingNeko.App/Components/Pages/DailyPractice.razor.js`
- [X] T020 [US3] Pass the browser timezone through schedule/section/start operations and validate future selected dates server-side in `src/TypingNeko.Application/Services/DailyPracticeService.cs`
- [X] T021 [US3] Render future date controls as disabled and provide accessible today/selected/locked states and a locked-day explanation in `src/TypingNeko.App/Components/Pages/DailyPractice.razor`
- [X] T022 [US3] Recalculate local today and availability on schedule refresh/re-entry so a newly arrived date unlocks automatically in `src/TypingNeko.App/Components/Pages/DailyPractice.razor`
- [X] T023 [US3] Add calendar tests for timezone-local today, future rejection, DST-short/long date intervals, and month/year week boundaries in `tests/TypingNeko.Application.Tests/DailyPracticeTests.cs`

**Checkpoint**: Client controls and direct application-service calls both enforce the future-date restriction.

---

## Phase 5: User Story 2 - Browse Weeks and Filter by Day (Priority: P2)

**Goal**: Make previous/next arrows update visible dates and route state reliably, including repeated clicks and overlapping loads.

**Independent Test**: Click each arrow repeatedly, verify every click changes the week exactly seven days and updates the seven date controls, URL, selection, and section without an extra click or stale response.

- [X] T024 [US2] Replace `history.replaceState` usage with Blazor `NavigationManager.NavigateTo(..., replace: true)` for week/day query changes and load schedules from query-bound parameter changes in `src/TypingNeko.App/Components/Pages/DailyPractice.razor` and `src/TypingNeko.App/Components/Pages/DailyPractice.razor.js`
- [X] T025 [US2] Add cancellation or monotonically increasing request IDs so a slower earlier schedule load cannot overwrite the latest week/day selection in `src/TypingNeko.App/Components/Pages/DailyPractice.razor`
- [X] T026 [US2] Preserve selected `groupId`, `weekStart`, and `date` across refresh and typing-session return navigation in `src/TypingNeko.App/Components/Pages/DailyPractice.razor` and `src/TypingNeko.App/Components/Pages/TypingTest.razor`
- [X] T027 [US2] Add component tests for previous/next single and repeated clicks, URL/query synchronization, month/year rollover, latest-request-wins behavior, and graceful operation when JavaScript interop fails in `tests/TypingNeko.App.Tests/DailyPracticeComponentTests.cs`
- [X] T028 [US2] Display exact annotation counts and completion status for each selected date while preserving date selection when moving between weeks in `src/TypingNeko.App/Components/Pages/DailyPractice.razor`
- [X] T029 [US2] Style the seven-day selector, week controls, empty/missing metadata states, and selected/today/completed/locked states for responsive layouts in `src/TypingNeko.App/wwwroot/app.css`

**Checkpoint**: Week navigation remains responsive and stable through repeated arrows, refresh, return navigation, and out-of-order async schedule results.

---

## Phase 6: Polish & Cross-Cutting Concerns

**Purpose**: Update the validation guide and verify existing room practice and both providers.

- [X] T030 Update exact annotation-date, DST boundary, migration cleanup, and week-navigation validation scenarios in `specs/006-daily-practice/quickstart.md`
- [X] T031 Run the focused daily service/component tests and the full solution suite; document any pre-existing unrelated failures in `specs/006-daily-practice/quickstart.md`
- [X] T032 Verify SQLite and PostgreSQL migration metadata/application and confirm room practice plus historical attempts remain intact in `specs/006-daily-practice/quickstart.md`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: Defines daily DTOs, Hypothesis source timestamp mapping, and service registrations.
- **Foundational (Phase 2)**: Depends on Setup; it blocks all stories because exact-date queries, persisted annotation identities, date intervals, and provider schemas must exist first.
- **User Story 1 (Phase 3)**: Depends on Foundation and delivers exact-date section membership plus daily typing.
- **User Story 3 (Phase 4)**: Depends on the Daily route/start path from US1; adds browser timezone handoff and explicit future lock UI and validation.
- **User Story 2 (Phase 5)**: Depends on the schedule view from US1; implements route-synchronized week browsing and latest-request-wins behavior. It can proceed alongside US3 after US1 with coordinated edits to the Daily page.
- **Polish (Phase 6)**: Depends on all desired stories being complete.

### User Story Dependencies

- **US1 (P1)**: Depends only on Setup and Foundation and is the first MVP increment.
- **US3 (P1)**: Requires US1's Daily start and schedule paths; must ship with MVP because future-date locking is essential.
- **US2 (P2)**: Builds on the US1 schedule view but is otherwise independent from future-lock behavior after US1.

### Parallel Opportunities

- T008 and T009 can run in parallel after T004–T006 because provider migrations update separate migration assemblies.
- Within US1, source timestamp mapping (T011–T012) can proceed independently from app-level daily presentation tasks after contracts are established; assignment service depends on both.
- After US1, US2 and US3 can be parallelized by separate contributors if their edits to `DailyPractice.razor` are coordinated.
- CSS work (T029) can run independently from application/service changes after the required UI state classes are established.

---

## Parallel Example: Provider Migrations

```text
After T004-T006 are complete:
Task: T008 SQLite migration and snapshot in src/TypingNeko.Infrastructure/Persistence/Migrations/
Task: T009 PostgreSQL migration and snapshot in src/TypingNeko.Infrastructure.PostgresMigrations/Migrations/
```

## Parallel Example: Schedule UI and Source Metadata

```text
After T001-T003 are complete:
Task: T011 Map Hypothesis created timestamps in src/TypingNeko.Application/Services/HypothesisSyncService.cs
Task: Prepare Daily schedule presentation in src/TypingNeko.App/Components/Pages/DailyPractice.razor
```

---

## Implementation Strategy

### MVP First

1. Complete Setup and Foundation, including nullable source creation-time migration and retirement of invalid provisional random assignments.
2. Complete US1 so exact-date annotation sections (uncapped and annotation-identity based) can be selected and practiced.
3. Complete US3 before MVP release; future dates must remain locked in UI and service validation.
4. Verify no existing session/attempt history is lost and normal room practice is unchanged.

### Incremental Delivery

1. Setup + Foundation: source creation timestamp, daily-target schema, date interval service, and both provider migrations.
2. US1: exact-date annotation snapshots and complete daily typing loop.
3. US3: browser-local date handling and future locks.
4. US2: route-backed week arrows and stale-request protection.
5. Polish and run quickstart/provider validation.
