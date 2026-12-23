# Tasks: Post-Round Word Retry

**Input**: Design documents from `specs/015-post-round-word-retry/`

**Prerequisites**: `plan.md`, `spec.md`, `research.md`, `data-model.md`, `contracts/typing-round-interaction.md`, and `quickstart.md`

**Tests**: Included because the plan and validation guide specify Node, bUnit, and application-level regression coverage for keyboard decisions, round sequencing, accessibility, and Daily Practice completion.

**Organization**: Tasks are grouped by user story. Each story phase has an independent validation criterion.

## Phase 1: Setup

**Purpose**: The existing .NET solution and application/test projects already match the implementation plan. No project initialization or dependency changes are needed.

_No setup tasks required._

---

## Phase 2: Foundational

**Purpose**: Add the deterministic, dependency-free session-state functions used by the typing page and directly unit tested in the story phases.

- [X] T001 Create pure session round-state helpers for round initialization, option selection/confirmation, ordered retry indexes, and guarded advancement in `src/TypingNeko.App/wwwroot/js/TypingRoundState.mjs`

**Checkpoint**: Shared round state can be consumed without changing the existing practice page or server persistence model.

---

## Phase 3: User Story 1 - Mark Words for Another Round (Priority: P1) 🎯 MVP

**Goal**: After each correctly completed initial-round word, require a Retry/Not retry choice, then replay confirmed retry words once in original order before completing the same session.

**Independent Test**: Complete a multi-word session, select Retry for a subset and Not retry for the rest, and verify only selected words play once in original order before the existing completion summary. Verify an empty retry list skips the follow-up pass.

### Tests for User Story 1

- [X] T002 [P] [US1] Add Node tests for first-arrow selection, same-arrow confirmation, opposite-arrow reselection, no unconfirmed advancement, ordered unique retry selection, and one follow-up round in `tests/TypingNeko.App.Tests/TypingRoundStateTests.mjs`
- [X] T003 [P] [US1] Extend Daily Practice tests to confirm repeated successful attempts for an assigned word retain distinct-word summary counts and the session remains completable after every assigned word has a successful attempt in `tests/TypingNeko.Application.Tests/DailyPracticeTests.cs`

### Implementation for User Story 1

- [X] T004 [US1] Integrate the decision state into the successful-word context pause, consume Left/Right Arrow for select-then-confirm, prevent Space/Enter from bypassing the required choice, and ignore duplicate confirmation input in `src/TypingNeko.App/Components/Pages/TypingTest.razor.js`
- [X] T005 [US1] Advance through the initial round, start the retry pass only when confirmed retry indexes exist, type retry targets in original session order without offering another decision, preserve the original trace roster/progress, and defer final session completion until all retry targets finish in `src/TypingNeko.App/Components/Pages/TypingTest.razor.js`

**Checkpoint**: Keyboard-only users can complete the initial and optional retry rounds, and the same regular or Daily Practice session completes only at the end.

---

## Phase 4: User Story 2 - Make a Clear, Reversible Choice (Priority: P2)

**Goal**: Make selection and confirmation understandable, accessible, and available to pointer/touch users while matching TypingNeko's current visual language.

**Independent Test**: Open a completed-word decision, select each choice with pointer/touch, change selection before confirming, and confirm using its visible action. Verify accessible labels/states, focus visibility, and readable layout at desktop and narrow viewport widths.

### Tests for User Story 2

- [X] T006 [P] [US2] Add Node tests for switching selected choices without committing and guarding duplicate confirmation across keyboard and pointer actions in `tests/TypingNeko.App.Tests/TypingRoundStateTests.mjs`
- [X] T007 [P] [US2] Add bUnit assertions for both labeled choice cards, selected-state semantics, separate confirmation controls, keyboard hints, and initially unselected markup in `tests/TypingNeko.App.Tests/ComponentsTests.cs`

### Implementation for User Story 2

- [X] T008 [P] [US2] Render Retry and Not retry choice cards with accessible names, Not retry selected by default, arrow-key hints, and one centered confirmation action in `src/TypingNeko.App/Components/Pages/RetryDecision.razor`
- [X] T009 [US2] Wire delegated pointer/touch selection and confirmation events to the shared round-state helpers, update the choice accessibility state, and focus/restore the practice surface appropriately in `src/TypingNeko.App/Components/Pages/TypingTest.razor.js`
- [X] T010 [P] [US2] Style the selected/unselected choice cards and confirmation buttons for desktop and narrow viewports using TypingNeko's dark neutral, amber focus, and green completion palette without shifting the centered typing prompt in `src/TypingNeko.App/wwwroot/app.css`

**Checkpoint**: Pointer/touch users can select and confirm either choice, assistive technology can identify state, and the decision remains legible without disrupting typing/context layout.

---

## Phase 5: Polish & Cross-Cutting Concerns

**Purpose**: Validate the complete feature against its quickstart and protect existing typing, trace retry, summary, and daily-practice behavior.

- [X] T011 Run the Node state tests, bUnit choice accessibility tests, Daily Practice application tests, and full solution suite; review the authenticated keyboard, pointer/touch, and responsive manual scenarios in `specs/015-post-round-word-retry/quickstart.md`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No work required; the current solution structure is already in place.
- **Foundational (Phase 2)**: T001 provides shared state helpers and blocks story implementation.
- **User Stories (Phase 3+)**: US1 follows T001; US2 follows the state semantics and core pause established in US1. Each story has its own validation criterion.
- **Polish (Phase 5)**: T011 runs after both story phases.

### User Story Dependencies

- **User Story 1 (P1)**: Depends only on T001. Delivers the required keyboard decision and optional retry pass; this is the MVP.
- **User Story 2 (P2)**: Builds on the US1 decision state and adds pointer/touch operation, rendered accessibility semantics, and theme-aligned responsive presentation.

### Within Each User Story

- Story tests are added before the corresponding UI/session integration tasks.
- T002 and T003 can run in parallel after T001 because they edit different test files.
- T004 precedes T005 because the decision pause must be integrated before the round-completion transition.
- T006 and T007 can run in parallel after US1 because they edit different test files.
- T008 and T010 can run in parallel because they edit distinct markup and stylesheet files; T009 depends on the data-role structure from T008.
- T011 depends on both story checkpoints.

## Parallel Execution Examples

### User Story 1

```text
After T001, run in parallel:
- T002: Node decision/round-state tests in tests/TypingNeko.App.Tests/TypingRoundStateTests.mjs
- T003: Daily Practice repeated-attempt regression in tests/TypingNeko.Application.Tests/DailyPracticeTests.cs

Then integrate T004, followed by T005 in the browser module.
```

### User Story 2

```text
After User Story 1, run in parallel:
- T006: Extend Node decision tests in tests/TypingNeko.App.Tests/TypingRoundStateTests.mjs
- T007: Add bUnit accessibility assertions in tests/TypingNeko.App.Tests/ComponentsTests.cs

After those tests, implement T008 markup and T010 styles in parallel; then wire T009 against the markup selectors.
```

## Implementation Strategy

### MVP First (User Story 1)

1. Complete T001 to establish shared transient state helpers.
2. Add and run T002/T003; confirm expected failures or missing coverage before integration.
3. Implement T004/T005, then run the US1 tests independently.
4. Stop at the US1 checkpoint to demonstrate keyboard selection, retry-list ordering, no-empty-round behavior, and delayed completion.

### Incremental Delivery

1. Complete setup (already satisfied) and foundational state helpers.
2. Deliver US1 as the MVP with keyboard-only select/confirm and a single optional retry pass.
3. Add US2 pointer/touch controls, accessible state, and visual polish.
4. Run quickstart and full solution validation after both stories.
