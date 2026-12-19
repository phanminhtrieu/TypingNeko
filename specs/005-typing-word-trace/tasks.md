# Tasks: Typing Word Trace

**Input**: Design documents from `specs/005-typing-word-trace/`

**Prerequisites**: [plan.md](plan.md), [spec.md](spec.md), [research.md](research.md), [data-model.md](data-model.md), [UI behavior contract](contracts/typing-word-trace-ui.md), [quickstart.md](quickstart.md)

**Organization**: Tasks are grouped by user story. This feature has one independently testable P1 story. Tests are included because the feature specification explicitly defines independently testable acceptance criteria and requires measurable verification; automated rendering checks use the existing bUnit setup, while actual browser keyboard/scroll behavior is validated via the quickstart scenarios.

## Phase 1: Setup

**Purpose**: Confirm existing app/test structure and avoid unnecessary project/dependency setup.

- [ ] T001 Verify the existing Blazor typing page, JavaScript session module, stylesheet, and bUnit test project paths in `src/TypingNeko.App/Components/Pages/TypingTest.razor`, `src/TypingNeko.App/Components/Pages/TypingTest.razor.js`, `src/TypingNeko.App/wwwroot/app.css`, and `tests/TypingNeko.App.Tests/ComponentsTests.cs`.

## Phase 2: Foundational

**Purpose**: Establish a shared trace markup/state contract before story-specific rendering and progression work.

- [ ] T002 Define a consistent trace container, row data attributes, state classes, and accessible status semantics in `src/TypingNeko.App/Components/Pages/TypingTest.razor` for JS updates and both active/result surfaces.

---

## Phase 3: User Story 1 - Trace Words in a Typing Session (Priority: P1) 🎯 MVP

**Goal**: Show the full ordered session list, identify upcoming/current/completed and most-recently-submitted words, support review with smooth auto-scroll and hidden scrollbar, and honor the Tab-to-trace/Escape-to-restart keyboard behavior.

**Independent Test**: Start a session with several words; verify ordered initial states; submit an incorrect word and verify no state change; correctly submit and confirm the row is submitted/recent while still current through the context pause; continue and confirm advancement; review older/later words with the keyboard; restart with Escape; complete the session and confirm all rows completed on the result surface with no current row.

### Tests for User Story 1

- [ ] T003 [P] [US1] Add bUnit coverage for the ordered trace markup, initial current/upcoming state, accessible label and focusable container, and completed trace rendering on the result surface in `tests/TypingNeko.App.Tests/ComponentsTests.cs`.

### Implementation for User Story 1

- [ ] T004 [US1] Render every session word in order as an accessible labelled trace in both active and completed result branches, with initial current/upcoming state, per-row non-color status text, current-step semantics, most-recent marker, and restart-reset identity in `src/TypingNeko.App/Components/Pages/TypingTest.razor`.
- [ ] T005 [US1] Synchronize trace rows at existing client session lifecycle transitions in `src/TypingNeko.App/Components/Pages/TypingTest.razor.js`: leave states unchanged for incorrect submissions; mark a correct row submitted/recent immediately while it remains current through context; mark it completed and advance only on continue; complete all rows and remove current state at final completion; reset on session initialization/restart.
- [ ] T006 [US1] Implement Tab focus transfer from the active typing surface to the trace, normal Tab traversal out of the trace, keyboard scrolling while the trace container is focused, and Escape restart from typing/trace focus; remove conflicting Tab-to-restart behavior in the completed result state in `src/TypingNeko.App/Components/Pages/TypingTest.razor.js` and update user-facing shortcut labels/help text in `src/TypingNeko.App/Components/Pages/TypingTest.razor`.
- [ ] T007 [US1] Style the desktop side trace and responsive narrow-screen layout, bounded independent overflow, hidden cross-browser scrollbar, visible keyboard focus, non-color state indicators, and progress-driven smooth auto-scroll styles in `src/TypingNeko.App/wwwroot/app.css`.
- [ ] T008 [US1] Validate Tab/Escape focus and restart behavior, incorrect/correct/context/final state transitions, review of 25/50/100 words, hidden-scrollbar pointer/touch/keyboard scrolling, responsive layout, and reduced-motion behavior using the browser scenarios in `specs/005-typing-word-trace/quickstart.md`.

**Checkpoint**: User Story 1 is independently functional when bUnit assertions and all documented browser scenarios pass.

---

## Phase 4: Polish & Cross-Cutting Concerns

**Purpose**: Verify regressions and specification coverage after the story implementation.

- [ ] T009 Run the complete test suite with `dotnet test TypingNeko.slnx` and resolve any regressions in the touched implementation/test files.
- [ ] T010 Review the implementation against `specs/005-typing-word-trace/spec.md` and `specs/005-typing-word-trace/contracts/typing-word-trace-ui.md`; confirm no trace state persists outside the active/result session UI.

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependency; verify paths before coding.
- **Foundational (Phase 2)**: Depends on setup and defines the markup/JS contract; blocks story implementation.
- **User Story 1 (Phase 3)**: Depends on foundational markup contract; only story in this feature.
- **Polish (Phase 4)**: Depends on User Story 1 implementation and browser checks.

### User Story Dependencies

- **US1 (P1)**: Depends on Phase 2 only. No other user stories exist.

### Within User Story 1

- T003 is a rendering test task and can run independently in its own test file before implementation; it must be completed before the related markup assertions are expected to pass.
- T004, T005, and T007 touch different files and can be implemented in parallel after T002. T006 modifies both the JS file and the Razor file and therefore should run after or be coordinated with T004/T005 to avoid overlapping edits.
- T008 depends on T004–T007.
- T009 and T010 depend on T008.

## Parallel Opportunities

- **After T002**: T004 (Razor markup), T005 (JS state transitions), and T007 (CSS) are separated by file and can proceed in parallel, with shared selectors/data attributes from T002.
- **Testing**: T003 can be prepared independently in `ComponentsTests.cs`; verify failing assertions only once test fixtures and markup are in place.
- **Serial work**: T006 coordinates the shortcut lifecycle across Razor and JS and should be sequenced after the overlapping implementation edits; browser validation and polish are sequential.

## Parallel Example: User Story 1

```text
Task: T003 Add bUnit trace rendering assertions in tests/TypingNeko.App.Tests/ComponentsTests.cs
Task: T005 Implement progress-state updates in src/TypingNeko.App/Components/Pages/TypingTest.razor.js
Task: T007 Add trace layout and scroll styles in src/TypingNeko.App/wwwroot/app.css
```

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Verify existing app/test paths (T001), then agree the DOM/data contract (T002).
2. Implement the single P1 story: add component rendering tests and markup/state, JS transitions and shortcuts, and responsive styles (T003–T007).
3. Run browser validation (T008), then the solution test suite and final spec/contract review (T009–T010).
4. No additional stories or database changes are required.

## Notes

- Every task is a single unchecked checkbox with sequential ID, optional `[P]`, story label only within the story phase, and explicit repository file path(s).
- The accepted behavior changes existing Tab-to-restart semantics: Tab focuses the trace during active practice; Escape restarts. On result, Tab must not restart.
- Follow the UI contract: rows are informational and not individually tabbable; the trace container itself has visible focus styling and keyboard scrolling.
