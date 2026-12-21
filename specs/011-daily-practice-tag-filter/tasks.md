# Tasks: Daily Practice Tag Filter

**Input**: Design documents from `specs/011-daily-practice-tag-filter/`

**Prerequisites**: [plan.md](plan.md), [spec.md](spec.md), [research.md](research.md), [data-model.md](data-model.md), [contracts/daily-practice-tag-selection.md](contracts/daily-practice-tag-selection.md)

**Tests**: Included because the design's quickstart defines automated test coverage for selection behavior, persistent assignment isolation, chooser actions, and migration compatibility.

**Organization**: Tasks are grouped by user story after shared persistence prerequisites so the chooser, select-all behavior, and cancellation/empty recovery can be implemented and verified in increments.

## Phase 1: Setup

**Purpose**: Reuse the existing .NET solution and test projects; no project initialization or new dependency is required for this feature.

No setup tasks are needed.

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Add selection-aware assignment persistence while preserving existing section snapshots and linked history. User-story implementation depends on this schema foundation.

- [X] T001 Add tag-selection fingerprint and canonical selected-tag snapshot properties to `src/TypingNeko.Domain/Entities/DailyPracticeEntities.cs`
- [X] T002 Configure legacy defaults and selection-aware unique assignment index in `src/TypingNeko.Infrastructure/Persistence/TypingNekoDbContext.cs`
- [X] T003 [P] Add SQLite migration `src/TypingNeko.Infrastructure/Persistence/Migrations/20261221084502_AddDailyPracticeTagSelection.cs` and update its designer and model snapshot without deleting existing assignment/session/attempt data
- [X] T004 [P] Add PostgreSQL migration `src/TypingNeko.Infrastructure.PostgresMigrations/Migrations/20261221084547_AddDailyPracticeTagSelection.cs` and update its designer and model snapshot without deleting existing assignment/session/attempt data
- [X] T005 Verify migrated legacy assignment rows and the new selection-aware key in `tests/TypingNeko.Application.Tests/DailyPracticeTests.cs`

**Checkpoint**: Existing sections retain IDs, snapshots, and progress; new sections can be keyed by selection identity in both providers.

---

## Phase 3: User Story 1 - Choose Tags Before Daily Practice (Priority: P1) 🎯 MVP

**Goal**: After a learner selects a room, show their configured tags, allow individual selection changes, and use the confirmed set for the selected room's Daily Practice schedule and section.

**Independent Test**: Select a room, deselect one of multiple configured tags, confirm, and verify only matching words are scheduled/practiced and progress remains separate from another selected set.

### Tests for User Story 1

- [X] T006 [US1] Add service tests for configured-tag validation, OR matching, filtered date counts, and distinct same-date assignments in `tests/TypingNeko.Application.Tests/DailyPracticeTests.cs`
- [X] T007 [US1] Add room-selection UI tests for chooser defaults, individual toggles, filtered routing, and selection continuity in `tests/TypingNeko.App.Tests/DailyPracticeRoomSelectionTests.cs`

### Implementation for User Story 1

- [X] T008 [US1] Extend schedule, section, and start contracts to represent the selected tag set in `src/TypingNeko.Application/Contracts/DailyPracticeContracts.cs`
- [X] T009 [US1] Validate selections against the learner's configured tags and apply the filter consistently to date counts, section creation/reconciliation, start, assignment restart, and stable assignment lookup in `src/TypingNeko.Application/Services/DailyPracticeService.cs`
- [X] T010 [US1] Add room-selection popup state, default-all tag list, independent tag toggles, confirmation, and filter-preserving schedule/start navigation in `src/TypingNeko.App/Components/Pages/DailyPractice.razor`
- [X] T011 [US1] Style the responsive tag-selection dialog, tag rows, select-all affordance, and focus states in `src/TypingNeko.App/wwwroot/app.css`

**Checkpoint**: A confirmed subset filters today's practice and all browsed dates, while same-set re-entry resumes the same assignment and different sets use separate progress.

---

## Phase 4: User Story 2 - Select All Tags (Priority: P1)

**Goal**: Provide a single action that selects every configured tag and preserves the existing all-vocabulary Daily Practice behavior.

**Independent Test**: Deselect multiple tags, activate Select all, confirm that every tag is selected, then verify the resulting practice includes eligible words for all configured tags.

### Tests for User Story 2

- [X] T012 [US2] Add UI coverage for Select all after individual deselection and all-tags routing in `tests/TypingNeko.App.Tests/DailyPracticeRoomSelectionTests.cs`

### Implementation for User Story 2

- [X] T013 [US2] Implement the idempotent Select all action and selected-state announcement in `src/TypingNeko.App/Components/Pages/DailyPractice.razor`

**Checkpoint**: Select all restores the full configured tag set without changing configured tags or creating a different result for ordering-only differences.

---

## Phase 5: User Story 3 - Cancel or Recover from an Empty Selection (Priority: P2)

**Goal**: Let the learner cancel without starting practice, prevent confirmation of an empty selection, and preserve the existing no-configured-tags path.

**Independent Test**: Open the chooser and cancel; reopen and deselect all tags to verify confirmation is blocked with guidance; separately verify an explicitly empty configured-tag list can proceed without a chooser.

### Tests for User Story 3

- [X] T014 [US3] Add UI tests for cancellation, empty-selection confirmation state, and the no-configured-tags bypass in `tests/TypingNeko.App.Tests/DailyPracticeRoomSelectionTests.cs`

### Implementation for User Story 3

- [X] T015 [US3] Implement cancel-to-room-choices, empty-selection guidance and disabled confirmation, no-configured-tags bypass, and accessible dialog keyboard interactions in `src/TypingNeko.App/Components/Pages/DailyPractice.razor`

**Checkpoint**: Cancel never starts a session, zero selected tags cannot be confirmed, and workspaces without configured tags retain the prior Daily Practice flow.

---

## Phase 6: Polish & Cross-Cutting Concerns

**Purpose**: Validate security boundaries, migrations, complete story interactions, and quickstart acceptance scenarios.

- [X] T016 Verify query-supplied tags are URL-safe and revalidated for the authenticated learner across schedule, start, and return navigation in `src/TypingNeko.App/Components/Pages/DailyPractice.razor`
- [X] T017 Run Application and App test suites and resolve regressions in `tests/TypingNeko.Application.Tests/DailyPracticeTests.cs` and `tests/TypingNeko.App.Tests/DailyPracticeRoomSelectionTests.cs`
- [X] T018 Validate the quickstart room-selection, week-browsing, same/different-set progress, keyboard, and legacy-migration scenarios using automated suites plus browser checks in `specs/011-daily-practice-tag-filter/quickstart.md`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No changes; existing solution and test projects are used.
- **Foundational (Phase 2)**: Required before story implementation. T001 → T002 → T003 and T004 (parallel) → T005.
- **User Stories (Phase 3+)**: Begin after Phase 2. US1 is the MVP base and is required before US2/US3 because those stories extend the chooser created by US1.
- **Polish (Phase 6)**: Depends on all selected stories being complete.

### User Story Dependencies

- **US1 (P1)**: First implementable story after Phase 2; delivers the essential individual tag selection and filtered practice flow.
- **US2 (P1)**: Depends on the US1 chooser and its selected-state model; adds the separately requested Select all action.
- **US3 (P2)**: Depends on the US1 chooser; adds cancellation, empty-selection recovery, and explicit empty-config compatibility.

### Parallel Opportunities

- T003 and T004 edit different provider migration projects and can run in parallel after T002.
- After Phase 2, test work for US1 in T006 and T007 touches different test projects/files and can be authored in parallel before implementation.
- US2 and US3 test additions are in the same App test file and should be done sequentially; their implementation changes the same Blazor component and should also be sequential.
- No separate user-story implementation can proceed independently of US1 because both later stories extend the same popup flow.

---

## Parallel Example: Foundational Provider Migrations

```text
Task: T003 SQLite assignment-selection migration in src/TypingNeko.Infrastructure/Persistence/Migrations/20261221084502_AddDailyPracticeTagSelection.cs
Task: T004 PostgreSQL assignment-selection migration in src/TypingNeko.Infrastructure.PostgresMigrations/Migrations/20261221084547_AddDailyPracticeTagSelection.cs
```

## Parallel Example: User Story 1 Test Preparation

```text
Task: T006 Service filtering and assignment identity tests in tests/TypingNeko.Application.Tests/DailyPracticeTests.cs
Task: T007 Room chooser and navigation tests in tests/TypingNeko.App.Tests/DailyPracticeRoomSelectionTests.cs
```

---

## Implementation Strategy

### MVP First (User Story 1)

1. Complete Phase 2 persistence foundation, including both provider migrations.
2. Implement and validate US1 individual selection and filtered Daily Practice.
3. **Stop and validate** service filtering, same-set resumption, separate-set progress, and routing using the US1 independent test.
4. Demo the core flow; proceed to Select all and recovery behavior as separate increments.

### Incremental Delivery

1. Add selection-aware persistence without losing prior assignments.
2. Deliver US1: choose an individual tag subset and start/browse the filtered room's practice.
3. Deliver US2: select all configured tags in one action.
4. Deliver US3: cancel, prevent empty selection, and bypass chooser for no configured tags.
5. Run the full quickstart acceptance sequence and both focused test projects.

---

## Notes

- Every task includes a checkbox, sequential ID, optional parallel marker, required user-story label for story phases, and an exact file path.
- Tests are included because the feature's quickstart explicitly calls for automated coverage of service, UI, and migration behavior.
- Existing configured tags continue to control Hypothesis synchronization; this feature's subset is only a Daily Practice filter.
