# Tasks: Typing Word Trace

**Input**: Design documents from `specs/005-typing-word-trace/`

**Prerequisites**: [plan.md](plan.md), [spec.md](spec.md), [research.md](research.md), [data-model.md](data-model.md), [UI behavior contract](contracts/typing-word-trace-ui.md), [quickstart.md](quickstart.md)

**Organization**: Tasks are grouped by user story. This feature has one independently testable P1 story. Tests are not listed because the specification and user request do not require TDD or additional test cases.

## Format: `- [ ] [TaskID] [P?] [Story?] Description with file path`

Every implementation task is explicitly scoped to existing feature files. Setup and polish tasks have no story label; user-story tasks use `[US1]`.

## Phase 1: Setup

**Purpose**: Confirm the existing project structure and prepare the feature surface.

- [x] T001 Verify the existing typing page, JavaScript practice module, trace component, stylesheet, and application test project in `src/TypingNeko.App/Components/Pages/TypingTest.razor`, `src/TypingNeko.App/Components/Pages/TypingTest.razor.js`, `src/TypingNeko.App/Components/Pages/WordTrace.razor`, `src/TypingNeko.App/wwwroot/app.css`, and `tests/TypingNeko.App.Tests/ComponentsTests.cs`.

## Phase 2: Foundational

**Purpose**: Establish the shared trace markup and transient state contract required by all story behavior.

**⚠️ CRITICAL**: No user-story implementation can begin until this phase is complete.

- [x] T002 Define the shared trace container, ordered row attributes, status classes, submitted-index semantics, and accessible labels in `src/TypingNeko.App/Components/Pages/WordTrace.razor`.
- [x] T003 Update the trace and typing page parameters in `src/TypingNeko.App/Components/Pages/TypingTest.razor` so the active and result branches consistently receive session words, current index, submitted indexes, latest-submission index, and completion state.

**Checkpoint**: Foundation ready; trace markup and state inputs are stable for user-story implementation.

## Phase 3: User Story 1 - Trace and Retry Submitted Words (Priority: P1) 🎯 MVP

**Goal**: Display the ordered session trace, synchronize current/completed/submitted states, keep the typing prompt viewport-centered, and allow every submitted/completed row to be retried while preserving the suspended normal target.

**Independent Test**: Start a multi-word session, submit and advance through at least two words, verify context-pause and completion states, partially type the normal current word, retry an earlier submitted/completed row by pointer and keyboard, complete the retry, and verify the suspended word resumes empty while other progress and session order remain unchanged. Verify Tab/Escape behavior, responsive scrolling, centering, and 25/50/100-word review.

### Implementation for User Story 1

- [x] T004 [P] [US1] Render all session words and distinct current/completed/upcoming/submitted states in `src/TypingNeko.App/Components/Pages/WordTrace.razor`, including explicit non-color status text and `aria-current="step"` for the active row.
- [x] T005 [P] [US1] Render a native retry button on every submitted/completed row during active normal practice and omit retry controls during context/loading and completed-result states in `src/TypingNeko.App/Components/Pages/WordTrace.razor`.
- [x] T006 [US1] Integrate the trace with active and completed result branches in `src/TypingNeko.App/Components/Pages/TypingTest.razor`, preserving session word order and resetting all submitted/completed state on restart or word-count change.
- [x] T007 [US1] Track submitted indexes and latest-submission identity in `src/TypingNeko.App/Components/Pages/TypingTest.razor.js`, updating each trace row immediately after accepted submission and on continuation/final completion without marking unsuccessful attempts as submitted.
- [x] T008 [US1] Implement temporary retry mode for any submitted/completed row in `src/TypingNeko.App/Components/Pages/TypingTest.razor.js`: save the normal current index, discard the suspended word's partial input, mount the selected word, preserve normal cursor/completion/count/order, and leave incorrect retries active.
- [x] T009 [US1] Complete retry/resume flow in `src/TypingNeko.App/Components/Pages/TypingTest.razor.js` and `src/TypingNeko.App/Components/Pages/TypingTest.razor`: after a correct retry is continued, restore the suspended normal word with empty input, preserve other completed rows, and return focus to the typing surface.
- [x] T010 [US1] Connect trace retry activation to existing `RecordAttemptFromClientAsync` and `ResolveContextFromClientAsync` calls in `src/TypingNeko.App/Components/Pages/TypingTest.razor.js` and `src/TypingNeko.App/Components/Pages/TypingTest.razor`, ensuring stale context results cannot replace retry/resume state and retries use the existing attempt persistence path.
- [x] T011 [US1] Implement Tab-to-trace and Escape-to-restart behavior in `src/TypingNeko.App/Components/Pages/TypingTest.razor.js`, without trapping Tab at the trace and without restarting when Tab is pressed from the active typing surface or result view.
- [x] T012 [US1] Implement bounded, independently scrollable trace overflow and hidden cross-browser scrollbar behavior in `src/TypingNeko.App/wwwroot/app.css`, keeping the scrollbar operable by pointer, touch, arrow keys, Page Up/Down, Home, and End.
- [x] T013 [US1] Keep the typing target horizontally centered independently of the trace, use a smaller responsive target size that remains on one line, and add desktop/narrow responsive layouts, visible focus indicators, non-color status styling, and reduced-motion behavior in `src/TypingNeko.App/wwwroot/app.css`.
- [x] T014 [US1] Implement progress-triggered smooth trace scrolling and reduced-motion fallback in `src/TypingNeko.App/Components/Pages/TypingTest.razor.js`, revealing the current or recently submitted row without stealing focus during user review.
- [x] T015 Run browser validation for initial, incorrect, context-pause, retry, resume, completion, restart, Tab/Escape, 25/50/100-word scrolling, prompt centering, smaller no-wrap target sizing, mixed-case matching, responsive layout, hidden scrollbar, and reduced-motion scenarios in `specs/005-typing-word-trace/quickstart.md`.
- [x] T016 Run `dotnet test TypingNeko.slnx` from the repository root and resolve regressions caused by the trace feature in `src/TypingNeko.App/`, `src/TypingNeko.Application/`, and `tests/TypingNeko.App.Tests/`.
- [x] T017 Review `specs/005-typing-word-trace/spec.md`, `specs/005-typing-word-trace/contracts/typing-word-trace-ui.md`, and `specs/005-typing-word-trace/quickstart.md` against the implementation and confirm every submitted/completed row is retryable, upcoming rows are not interactive, and no API/schema/persistence changes were introduced.
- [x] T018 [P] [US1] Update the main target CSS in `src/TypingNeko.App/wwwroot/app.css` to use a larger responsive font range, fit the complete word on one line, and keep the target centered without horizontal overflow across desktop and narrow widths.
- [x] T019 [P] [US1] Update target mounting and exact submission in `src/TypingNeko.App/Components/Pages/TypingTest.razor.js` to preserve displayed capitalization while normalizing typed and target text case-insensitively for per-letter progress and final matching, including retry targets.
- [x] T020 [US1] Validate responsive no-wrap sizing and mixed-case/mixed-lowercase matching for normal and retry targets in `specs/005-typing-word-trace/quickstart.md` across desktop, tablet, and mobile widths.

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies; can start immediately.
- **Foundational (Phase 2)**: Depends on setup; blocks all user-story work.
- **User Story 1 (Phase 3)**: Depends on foundational phase completion.
- **Polish (Phase 4)**: Depends on User Story 1 implementation and browser validation.

### User Story Dependencies

- **US1 (P1)**: Independent; depends only on Phase 2 and is the sole MVP increment.

### Within User Story 1

- T004–T005 render the trace markup and can proceed in parallel after the shared state contract in T002–T003 is stable.
- T007–T010 form the JS retry/progression chain and should remain coordinated with T004–T006.
- T011–T014 cover keyboard, retry integration, overflow, layout, and scrolling behavior and can proceed after shared selectors/DOM contract are stable.
- T015 depends on T004–T014; T016–T017 depend on T015.

## Parallel Opportunities

- T004 and T005 can proceed in parallel in `WordTrace.razor` after T002–T003 define selectors and parameters.
- T012 and T013 can proceed in parallel in `app.css`.
- T011 and T014 can proceed independently in `TypingTest.razor.js` after T007 establishes trace state update attributes.

## Parallel Example: User Story 1

```text
T004 trace row rendering in src/TypingNeko.App/Components/Pages/WordTrace.razor
T005 submitted-row retry controls in src/TypingNeko.App/Components/Pages/WordTrace.razor
T012 trace overflow/scrollbar CSS in src/TypingNeko.App/wwwroot/app.css
T013 prompt centering and responsive CSS in src/TypingNeko.App/wwwroot/app.css
```

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Complete T001–T003 to stabilize the existing app structure and trace contract.
2. Implement T004–T014 for the complete P1 trace and retry increment.
3. Run T015–T017 for browser, regression, and specification validation.
4. Do not add another user story or persistence/API work.

## Notes

- Every task uses a sequential ID and an exact repository file path.
- Every submitted/completed row is retryable during active normal practice; context/loading and completed-result states do not expose retry controls.
- Upcoming and never-submitted rows remain informational and are not interactive.
- Tab moves focus to the trace; Escape restarts the active practice; the result view does not restart on Tab.
- The typing prompt remains horizontally centered independently of the trace layout.
