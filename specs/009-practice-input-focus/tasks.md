# Tasks: Practice Input Focus

**Input**: Design documents from `specs/009-practice-input-focus/`

**Prerequisites**: [plan.md](plan.md), [spec.md](spec.md), [research.md](research.md), [data-model.md](data-model.md), [quickstart.md](quickstart.md)

**Tests**: No test-writing tasks are included because the feature specification does not request TDD or new automated tests. Browser validation remains part of the final verification task.

**Organization**: Tasks are grouped by user story; this feature has one independently verifiable user story.

## Phase 1: Setup

**Purpose**: No setup tasks are needed. The existing .NET 10 Blazor app and app test project already provide the required structure and dependencies.

## Phase 2: Foundational

**Purpose**: No shared prerequisites are needed; the change is localized to the existing practice page lifecycle.

## Phase 3: User Story 1 - Start Typing Immediately (Priority: P1) 🎯 MVP

**Goal**: Ensure the active typing target is ready for the first keystroke as soon as a learner enters practice, including the dashboard-to-room-selection daily-practice flow, without disrupting later intentional focus changes.

**Independent Test**: From the dashboard, start Daily Practice, choose a room with a section today, and type the first character as soon as the first word appears without clicking. Repeat with direct room practice and schedule-based daily practice. Confirm next-word typing still works while focus remains on the typing target and that empty or completed states do not focus an unavailable typing target.

### Implementation for User Story 1

- [X] T001 [US1] Request initial typing focus for an active daily session loaded from `dailySessionId` in `src/TypingNeko.App/Components/Pages/TypingTest.razor`; consume the request only after the non-empty client session and keyboard handler are initialized, and preserve the existing focus behavior for regular room sessions.
- [X] T002 [US1] Ensure focus updates do not override a learner's deliberate focus on another practice control during session initialization or updates in `src/TypingNeko.App/Components/Pages/TypingTest.razor` and `src/TypingNeko.App/Components/Pages/TypingTest.razor.js`; retain current next-word behavior, which keeps typing ready when the typing target remains focused.

**Checkpoint**: The dashboard-to-room-selection daily path and other existing practice paths accept input immediately, while intentional focus movement and unavailable-session behavior remain intact.

## Phase 4: Polish & Cross-Cutting Concerns

**Purpose**: Verify the user story end to end across existing practice entry paths.

- [X] T003 Validate the practice focus lifecycle using the configured `https` launch profile: confirm daily and direct-room sessions focus the active typing target, the first character is received without clicking, Tab intentionally focuses the word trace, and source guards prevent focusing unavailable targets or stealing focus during word advancement in `specs/009-practice-input-focus/quickstart.md`, `src/TypingNeko.App/Components/Pages/TypingTest.razor`, and `src/TypingNeko.App/Components/Pages/TypingTest.razor.js`.

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No tasks; existing project structure is reused.
- **Foundational (Phase 2)**: No tasks; there are no shared blockers.
- **User Story 1 (Phase 3)**: Starts immediately. T002 refines the focus lifecycle implemented in T001.
- **Polish (Phase 4)**: T003 depends on T001 and T002 being complete.

### User Story Dependencies

- **User Story 1 (P1)**: No dependencies on other stories; it is the entire MVP.

### Parallel Opportunities

- No implementation tasks are marked parallelizable: both implementation tasks concern the same practice focus lifecycle and should be coordinated to avoid conflicting focus policies.
- Browser verification T003 follows both implementation tasks.

## Parallel Example: User Story 1

There are no safe parallel implementation tasks for this story. After T001 and T002 are complete, run the browser scenarios in T003.

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Complete T001 and T002 to establish consistent initial focus and preserve deliberate focus changes.
2. Complete T003 to validate the story independently using the dashboard-to-room-selection path and other active entry paths.
3. Stop after the user story checkpoint; no additional story phases are required.

### Incremental Delivery

This feature contains one user story. Deliver it as a single increment: implement the session focus lifecycle, then validate all acceptance scenarios without changing typing, scoring, or navigation rules.

## Notes

- `[P]` is omitted because no tasks can safely proceed in parallel.
- No data, service, endpoint, dependency, or contract changes are planned.
- The plan and research documents identify `TypingTest.razor` and its colocated JavaScript module as the implementation boundary.
- Browser validation used the configured `https` profile (port 7159). The first correct character was confirmed in both daily-session and direct-room practice without clicking; Tab moved focus to the trace. Full submission was avoided so the validation would not record completed test practice in the learner's history. Empty/completed and next-word focus behavior were checked against their existing render guards and word-transition implementation.