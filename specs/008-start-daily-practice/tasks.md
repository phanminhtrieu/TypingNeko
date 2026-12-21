# Tasks: Start Daily Practice

**Input**: Design documents from `specs/008-start-daily-practice/`

**Prerequisites**: `plan.md`, `spec.md`, `research.md`, `data-model.md`, `contracts/home-daily-entry.md`, `quickstart.md`

**Tests**: No separate test-writing tasks are listed; tests are optional unless explicitly requested in the specification or a TDD workflow is requested. Existing automated tests and the independent user-story scenarios remain validation steps.

**Organization**: Tasks are grouped by user story. US1 groundwork is already implemented; US2 implements the clarification's two outcomes when a learner chooses a room.

## Phase 1: Setup

**Purpose**: Project initialization. Existing .NET app and test projects are configured; no setup changes are required.

## Phase 2: Foundational

**Purpose**: Shared prerequisites. Existing authentication, room listing, Daily Practice schedule/session services, and static assets are available; no new API, storage, or shared infrastructure is needed.

## Phase 3: User Story 1 - Open Daily Practice (Priority: P1) 🎯 MVP

**Goal**: Replace the home hero with the centered supplied artwork as an accessible link to the Daily Practice room selector.

**Independent Test**: Render the home component; verify centered artwork, a purpose-revealing accessible name, a `/daily` destination, and preservation of the room-practice links. Confirm the SVG is included in publish output.

### Implementation Tasks

- [X] T001 [P] [US1] Use the existing `src/TypingNeko.App/wwwroot/images/start-no-background.svg` as the home-screen static artwork.
- [X] T002 [P] [US1] Remove the former hero and Aa styling and provide responsive centered artwork styles in `src/TypingNeko.App/wwwroot/app.css`.
- [X] T003 [US1] Render the artwork as an accessible `/daily` link and retain the refresh action, room cards, and progress content in `src/TypingNeko.App/Components/Pages/Home.razor`.
- [X] T004 [US1] Verify the home entry and preserved room-based Practice links in `tests/TypingNeko.App.Tests/ComponentsTests.cs`.

**Checkpoint**: Home entry is a working MVP to the existing room chooser.

## Phase 4: User Story 2 - Choose a Room for Daily Practice (Priority: P1)

**Goal**: After a learner selects a room, start that room's practice for today immediately if today's section exists; otherwise open the room's schedule with today selected.

**Independent Test**: Choose a room with an available section today and verify that the typing session opens immediately using only that room. Choose a room without a section today and verify that its weekly schedule opens with today highlighted and available earlier dates selectable.

### Implementation Tasks

- [X] T005 [US2] Replace direct room-card navigation with an async room-selection handler in `src/TypingNeko.App/Components/Pages/DailyPractice.razor`; resolve the browser's local timezone and local today, call the existing `DailyPracticeService.StartAsync` for the selected room and today, navigate to the existing typing-session URL with its session/timezone/return parameters when it returns a session, or navigate to `/daily` with the selected `groupId`, current `weekStart`, and `date=today` when it returns no section.
- [X] T006 [US2] Preserve the existing empty-room state and ensure every room choice stays scoped to its selected room in `src/TypingNeko.App/Components/Pages/DailyPractice.razor`; guard repeated activation during the async selection/start transition against duplicate sessions or navigation.

**Checkpoint**: Both room-choice outcomes work independently, preserve room isolation, and do not create an empty session when today's section is absent.

## Final Phase: Polish & Cross-Cutting Concerns

**Purpose**: Validate the complete entry and selected-room journey without changing existing room Practice or date/session rules.

- [X] T007 Run the App tests, solution build, and publish checks from `specs/008-start-daily-practice/quickstart.md`; confirm the published app contains `wwwroot/images/start-no-background.svg`.
- [X] T008 Complete both selected-room outcomes, the no-rooms empty state, responsive artwork, and existing room Practice preservation scenarios in `specs/008-start-daily-practice/quickstart.md` using the HTTPS launch profile and component tests.

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No tasks; projects are already configured.
- **Foundational (Phase 2)**: No tasks; existing auth, routing, room, schedule, and session operations provide the prerequisites.
- **User Stories (Phase 3+)**: US1 is complete. US2 reuses the established `/daily` chooser and services and is the remaining implementation work.
- **Polish (Final Phase)**: Depends on US2 completion.

### User Story Dependencies

- **User Story 1 (P1)**: Completed; the home entry routes to `/daily`.
- **User Story 2 (P1)**: Builds on the existing `/daily` room choices and the practice transition documented in the contract; no new dependency on the US1 implementation work is required.

### Within US2

- T005 implements the selection decision, local-date lookup, immediate session start, and empty-section fallback route as one component flow.
- T006 completes empty-state/room-scope preservation and repeat-activation guarding in that same selection flow; complete it after T005.
- T007 must pass before T008 browser scenarios.

## Parallel Opportunities

- The US1 asset and styling work (T001 and T002) target different files and were independently implementable; the home markup T003 follows them.
- US2 changes both tasks in `DailyPractice.razor`, so T005 and T006 are sequential and should not be parallelized.
- After implementation, run automated/publish validation before browser verification (T007 then T008).

## Parallel Example: User Story 1

```text
Completed task T001: Select existing app artwork in src/TypingNeko.App/wwwroot/images/start-no-background.svg
Completed task T002: Style centered responsive artwork in src/TypingNeko.App/wwwroot/app.css
Then completed task T003: Wire the accessible home action in src/TypingNeko.App/Components/Pages/Home.razor
Then completed task T004: Verify home and legacy Practice links in tests/TypingNeko.App.Tests/ComponentsTests.cs
```

## Implementation Strategy

### MVP First (User Story 1)

1. US1 is already delivered: the home artwork opens the `/daily` room selector.
2. Implement US2 T005–T006 to deliver the clarified automatic-start/fallback behavior.
3. Run T007, then independently verify both branches and preserved room Practice via T008.

### Incremental Delivery

1. Keep the existing home entry as the usable baseline.
2. Add room-selection auto-start and no-section fallback as one independently testable user-story increment.
3. Complete automated, publish, and browser validation.

## Notes

- Task IDs are sequential; each task line includes a checkbox, ID, required story label where applicable, and a concrete file path.
- [P] is used only for independent work in different files; tasks for the same component are deliberately sequential.
- The clarified implementation must use existing room-scoped daily section and session operations and must never start an empty session.
