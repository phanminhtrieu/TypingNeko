# Tasks: Typing Annotation Comments

**Input**: Design documents from `/specs/014-typing-annotation-comments/`

**Prerequisites**: [plan.md](plan.md), [spec.md](spec.md), [research.md](research.md), [data-model.md](data-model.md), [contracts/](contracts/)

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Confirm feature inputs and establish implementation boundaries

- [x] T001 Review existing Hypothesis sync, practice payload, typing state machine, and migration conventions for feature 014 in `src/TypingNeko.Application/Services/HypothesisSyncService.cs`, `src/TypingNeko.App/Components/Pages/TypingTest.razor`, `src/TypingNeko.App/Components/Pages/TypingTest.razor.js`, and `src/TypingNeko.Infrastructure/Persistence/TypingNekoDbContext.cs`
- [x] T002 [P] Verify the active feature contract and UI constraints in `specs/014-typing-annotation-comments/contracts/typing-annotation-comments-ui.md`
- [x] T003 [P] Record the model and migration requirements in `src/TypingNeko.Domain/Entities/HypothesisAnnotation.cs`, `src/TypingNeko.Infrastructure/Persistence/`, and `src/TypingNeko.Infrastructure.PostgresMigrations/Migrations/`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Core persistence and session-data prerequisites that MUST be complete before any user story implementation

**⚠️ CRITICAL**: No user story work can begin until this phase is complete

- [x] T004 Add nullable `CommentText` and `AuthorId` properties to `HypothesisAnnotation` in `src/TypingNeko.Domain/Entities/HypothesisAnnotation.cs`
- [x] T005 [P] Add Hypothesis response `text` and `user` author mapping fields in `src/TypingNeko.Infrastructure/Hypothesis/HypothesisModels.cs`
- [x] T006 Update SQLite annotation schema mapping for `CommentText` and `AuthorId` in `src/TypingNeko.Infrastructure/Persistence/TypingNekoDbContext.cs`
- [x] T007 Generate an SQLite migration for nullable annotation comment and author fields with a matching model snapshot in `src/TypingNeko.Infrastructure/Persistence/Migrations/`
- [x] T008 Generate a PostgreSQL migration for nullable annotation comment and author fields with a matching model snapshot in `src/TypingNeko.Infrastructure.PostgresMigrations/Migrations/`
- [x] T009 Map direct annotation `text`, author identity, and clear/update behavior during successful Hypothesis sync in `src/TypingNeko.Application/Services/HypothesisSyncService.cs`
- [x] T010 Add a shared application comment-resolution service for learner/room/author filtering, ordinary and daily relationships, whitespace handling, trimming/Form C normalization, and stable deduplication in `src/TypingNeko.Application/Services/`
- [x] T011 Add session-only `Comments` to the internal practice-word payload and preload it in `src/TypingNeko.App/Components/Pages/TypingTest.razor`

**Checkpoint**: Persistence, sync metadata, comment resolution, and practice payload foundations are ready

---

## Phase 3: User Story 1 - Read a Comment After Completing a Word (Priority: P1) 🎯 MVP

**Goal**: Display the learner’s own linked comment immediately after exact typing completion while preserving existing submission and context progression

**Independent Test**: Type a learner-authored commented practice word exactly, verify the floating comment appears before Space/Enter, continue normally, and verify retry/restoration behavior

### Implementation for User Story 1

- [x] T012 [US1] Extend `ClientPracticeWord` with the preloaded comments array in `src/TypingNeko.App/Components/Pages/TypingTest.razor`
- [x] T013 [US1] Invoke comment resolution for all current ordinary or daily session words before `startPracticeSession` in `src/TypingNeko.App/Components/Pages/TypingTest.razor`
- [x] T014 [US1] Detect exact normalized full-target completion in the character input path and call a comment reveal function without changing submit state in `src/TypingNeko.App/Components/Pages/TypingTest.razor.js`
- [x] T015 [US1] Add transient floating overlay elements and a polite live region to the typing page DOM lifecycle in `src/TypingNeko.App/Components/Pages/TypingTest.razor.js`
- [x] T016 [US1] Render only usable comments as literal text via DOM text APIs in `src/TypingNeko.App/Components/Pages/TypingTest.razor.js`
- [x] T017 [US1] Position and style the overlay outside normal flow with viewport bounds and internal overflow scrolling in `src/TypingNeko.App/wwwroot/app.css`
- [x] T018 [US1] Clear the overlay on target change, Space/Enter progression, retry transition, restart, and session disposal in `src/TypingNeko.App/Components/Pages/TypingTest.razor.js`
- [x] T019 [US1] Preserve existing accuracy, attempt, submitted-state, Space/Enter, and context reveal behavior after exact-match comment reveal in `src/TypingNeko.App/Components/Pages/TypingTest.razor.js`

**Checkpoint**: User Story 1 provides an independently testable exact-match comment overlay without changing practice progression

---

## Phase 4: User Story 2 - Review Comments from Multiple Annotations (Priority: P2)

**Goal**: Resolve and present every distinct learner-authored comment associated with a practice item

**Independent Test**: Complete a word associated with multiple learner-authored annotations, verify distinct comments appear once and comments from other authors do not appear

### Implementation for User Story 2

- [x] T020 [P] [US2] Implement ordinary-practice association across normalized matching highlights in `src/TypingNeko.Application/Services/`
- [x] T021 [P] [US2] Implement daily-practice association using the exact `SourceAnnotationId` in `src/TypingNeko.Application/Services/`
- [x] T022 [US2] Filter candidates by active learner, room, connected `HypothesisUserId`, and non-empty author identity in `src/TypingNeko.Application/Services/`
- [x] T023 [US2] Deduplicate comments after trimming, Unicode normalization, and stable URI/ID ordering in `src/TypingNeko.Application/Services/`
- [x] T024 [US2] Return each distinct comment as a separate readable item in the floating overlay in `src/TypingNeko.App/Components/Pages/TypingTest.razor.js`

**Checkpoint**: User Story 2 returns and presents complete distinct comments for ordinary and daily item relationships

---

## Phase 5: User Story 3 - Continue When No Comment Exists (Priority: P2)

**Goal**: Keep practice uninterrupted when comments are missing, blank, stale, or unsynchronized

**Independent Test**: Complete no-comment and blank-comment targets and verify no empty overlay appears while existing continuation behavior remains unchanged

### Implementation for User Story 3

- [x] T025 [US3] Exclude null, empty, and whitespace-only comment bodies during comment resolution in `src/TypingNeko.Application/Services/`
- [x] T026 [US3] Supply an empty comments array for items with no eligible comments in `src/TypingNeko.App/Components/Pages/TypingTest.razor`
- [x] T027 [US3] Keep exact completion hidden and preserve normal submission flow when the active comments array is empty in `src/TypingNeko.App/Components/Pages/TypingTest.razor.js`
- [x] T028 [US3] Prevent stale or prior-item comments from appearing during restart or session replacement in `src/TypingNeko.App/Components/Pages/TypingTest.razor.js`

**Checkpoint**: User Story 3 leaves no-comment practice fully functional without extra UI or flow steps

---

## Phase 6: Polish & Cross-Cutting Concerns

**Purpose**: Validation, safety, responsiveness, migration, and documentation cleanup

- [x] T029 [P] Validate Hypothesis sync create, update, clear, and failed-sync preservation behavior with focused coverage in `tests/TypingNeko.Application.Tests/`
- [x] T030 [P] Validate SQLite and PostgreSQL nullable comment/author fields and migration models in `tests/TypingNeko.Application.Tests/`
- [x] T031 [P] Validate learner/room isolation, author filtering, ordinary/daily association, whitespace handling, and deduplication in `tests/TypingNeko.Application.Tests/`
- [x] T032 [P] Validate practice payload inclusion and no-comment payload behavior in `tests/TypingNeko.App.Tests/`
- [x] T033 Add responsive overlay positioning and clear stale-content styling to `src/TypingNeko.App/wwwroot/app.css`
- [x] T034 Add or update manual comment-overlay validation notes in `specs/014-typing-annotation-comments/quickstart.md`
- [x] T035 Run `dotnet test TypingNeko.slnx` and the manual desktop/mobile quickstart scenarios, then fix feature regressions

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies; can start immediately.
- **Foundational (Phase 2)**: Depends on Setup completion; blocks all user story work.
- **User Stories (Phase 3+)**: Depend on Foundational completion and may proceed in priority order P1 → P2 → P3.
- **Polish (Phase 6)**: Depends on all desired user stories completing.

### User Story Dependencies

- **User Story 1 (P1)**: Depends on Foundational; no dependency on User Story 2 or 3 implementation.
- **User Story 2 (P2)**: Depends on Foundational comment resolution and payload; integrates with User Story 1 rendering but is independently testable.
- **User Story 3 (P3)**: Depends on Foundational and the overlay lifecycle established by User Story 1; independently testable for no-comment behavior.

### Within Each User Story

- Persistence and comment resolution precede session payload work.
- Session payload work precedes exact-match UI reveal work.
- Core rendering precedes cleanup and responsive integration.
- A story is complete only after its independent test can pass without later story work.

---

## Parallel Execution Examples

### User Story 1

- T014 exact-match detection and T015 DOM/live-region lifecycle can proceed together after T012–T013 establish the payload.
- T017 overlay CSS can proceed in parallel with T016 text rendering.
- T018 cleanup and T019 state-machine preservation should be reviewed together after the reveal path exists.

### User Story 2

- T020 ordinary matching and T021 daily exact-ID matching can proceed in parallel after the shared resolver contract exists.
- T022 author filtering and T023 normalization/deduplication can proceed in parallel as separate resolver stages.

### User Story 3

- T025 server-side comment filtering and T027 client empty-array behavior can proceed in parallel.
- T026 payload emptiness and T028 stale-overlay cleanup can proceed in parallel after T011 is complete.

---

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Complete Phase 1: Setup.
2. Complete Phase 2: Foundational.
3. Complete Phase 3: User Story 1.
4. Stop and validate exact-match timing, no submission change, responsive floating behavior, retry, and progression independently.
5. Deploy/demo only after the MVP checkpoint passes.

### Incremental Delivery

1. Complete Setup + Foundational → comment metadata and payload ready.
2. Add User Story 1 → exact-match single-comment MVP works.
3. Add User Story 2 → multiple and deduplicated comments work.
4. Add User Story 3 → missing comments remain silent.
5. Complete Polish → migration and cross-platform validation finish.

### Suggested MVP Scope

The MVP is Phase 3 (User Story 1), supported by Phase 1 and Phase 2. It delivers immediate single-comment display on exact completion while preserving the existing typing state machine.

## Notes

- Tasks use the required `- [ ] [TaskID] [P?] [Story?]` checklist format.
- All implementation tasks include exact workspace file paths or directories.
- [P] tasks affect different files or independent concerns and have no dependencies on incomplete story tasks.
- The MVP does not require public API endpoints or persisted comment-presentation history.
