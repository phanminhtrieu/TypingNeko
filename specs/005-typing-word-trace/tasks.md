# Tasks: Typing Word Trace

**Input**: Design documents from `specs/005-typing-word-trace/`

**Prerequisites**: [plan.md](plan.md), [spec.md](spec.md), [research.md](research.md), [data-model.md](data-model.md), [UI behavior contract](contracts/typing-word-trace-ui.md), [quickstart.md](quickstart.md)

**Organization**: Tasks are grouped by user story. This feature has one independently testable P1 story. Automated component assertions use the existing bUnit setup; client progression, retry/resume, keyboard focus, and scrolling are verified through the HTTPS browser scenarios in quickstart.

## Phase 1: Setup

**Purpose**: Confirm existing app/test structure and avoid unnecessary project/dependency setup.

- [X] T001 Verify the existing Blazor typing page, JavaScript session module, stylesheet, and bUnit test project paths in `src/TypingNeko.App/Components/Pages/TypingTest.razor`, `src/TypingNeko.App/Components/Pages/TypingTest.razor.js`, `src/TypingNeko.App/wwwroot/app.css`, and `tests/TypingNeko.App.Tests/ComponentsTests.cs`.

## Phase 2: Foundational

**Purpose**: Establish the shared trace markup/state contract before story-specific rendering and progression work.

- [X] T002 Define a consistent trace container, row data attributes, state classes, and accessible status semantics in `src/TypingNeko.App/Components/Pages/WordTrace.razor` for JS updates and both active/result surfaces.

---

## Phase 3: User Story 1 - Trace Words in a Typing Session (Priority: P1) 🎯 MVP

**Goal**: Show the full ordered session list, identify upcoming/current/completed and most-recently-submitted words, support review with smooth auto-scroll and hidden scrollbar, keep the typing target viewport-centered, allow retrying only the most-recently-submitted word through a native button while preserving normal session progress, and honor the Tab-to-trace/Escape-to-restart keyboard behavior.

**Independent Test**: Start a multi-word session; verify initial ordering/states; make an incorrect attempt and confirm no progress change; correctly submit a word and confirm it is marked recent while remaining current through context; continue and verify advancement. Partially type the next word, activate the latest-submission retry button by pointer and keyboard in separate runs, then verify the normal progress/count/order and prior completions remain intact, the partial input is discarded, the retry uses normal persistence/context, and focus returns to typing after resuming. Verify the target stays viewport-centered, review the trace with keyboard, restart with Escape, and complete the session with all rows complete on results.

### Tests for User Story 1

- [X] T003 [P] [US1] Add bUnit assertions for ordered trace markup, initial current/upcoming states, accessible label and scroll-container focusability, exactly one latest-submission retry button with accessible name, context-pause row semantics, and completed trace rendering in `tests/TypingNeko.App.Tests/ComponentsTests.cs`.

### Implementation for User Story 1

- [X] T004 [US1] Render every session word in order as an accessible labelled trace in both active and completed result branches; expose initial current/upcoming state, explicit non-color status text, current-step semantics, and a single native retry button only on the latest submitted row in `src/TypingNeko.App/Components/Pages/WordTrace.razor`; render it with the practice prompt and result in `src/TypingNeko.App/Components/Pages/TypingTest.razor`.
- [X] T005 [US1] Implement retry mode in `src/TypingNeko.App/Components/Pages/TypingTest.razor.js` without changing the normal session cursor, completion count, order, or completed statuses: on retry activation store the current index, discard its partial typed buffer immediately, and display the most-recently-submitted entry; after correct retry and context continuation restore the saved target with empty input, leave incorrect retry on the retry target, and keep the latest marker consistent.
- [X] T006 [US1] Wire the native retry button to the existing `RecordAttemptFromClientAsync` and `ResolveContextFromClientAsync` flow; prevent stale asynchronous context results from replacing retry/resume state, and return keyboard focus to the typing surface when retry starts/resumes in `src/TypingNeko.App/Components/Pages/TypingTest.razor.js` and `src/TypingNeko.App/Components/Pages/TypingTest.razor`.
- [X] T007 [US1] Implement viewport-independent centering of the typing target while retaining the side trace at desktop widths and a responsive narrow-screen layout; style bounded independent overflow, hidden cross-browser scrollbar, focus states, non-color row status, and progress-driven smooth auto-scroll with reduced-motion support in `src/TypingNeko.App/wwwroot/app.css`.
- [ ] T008 [US1] Validate pointer/keyboard retry, partial-input discard and resume, unchanged normal progress, persisted retry numbering/context order, returned focus, Tab/Escape behavior, viewport centering, 25/50/100-word trace review, hidden-scrollbar scrolling, responsive layout, and reduced-motion behavior using `specs/005-typing-word-trace/quickstart.md`. (Earlier HTTPS/Tab/Escape checks passed; new retry and centered-layout checks remain.)

**Checkpoint**: User Story 1 is independently functional when bUnit assertions and all documented browser scenarios pass.

---

## Phase 4: Polish & Cross-Cutting Concerns

**Purpose**: Verify regressions and specification coverage after the story implementation.

- [X] T009 Run the app component tests and complete regression suite with `dotnet test tests/TypingNeko.App.Tests/TypingNeko.App.Tests.csproj` and `dotnet test TypingNeko.slnx`; resolve regressions in touched files and separately report the existing Google authentication failures if still reproducible.
- [X] T010 Review the implementation against `specs/005-typing-word-trace/spec.md` and `specs/005-typing-word-trace/contracts/typing-word-trace-ui.md`; confirm retry behavior, centered layout, retry attempt accounting, and transient trace state match the refreshed design.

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

- T003 adds rendering assertions in the test file and should be completed before the new retry/button markup is implemented.
- T004 (trace component and parent markup), T005 (JS retry state), and T007 (CSS centering) can proceed after T003/T002 if edits remain isolated by files. T006 touches the JS and parent Razor files, so it follows T004/T005 or is coordinated with them.
- T008 depends on T004–T007.
- T009 and T010 depend on T008.

## Parallel Opportunities

- **After T003/T002**: T004 (Razor trace/control markup), T005 (JS retry state), and T007 (CSS centering/layout) can proceed in parallel if shared selectors and retry event names are agreed first.
- **Testing**: T003 can be prepared independently in `ComponentsTests.cs`; verify failing assertions only once test fixtures and markup are in place.
- **Serial work**: T006 coordinates the shortcut lifecycle across Razor and JS and should be sequenced after the overlapping implementation edits; browser validation and polish are sequential.

## Parallel Example: User Story 1

```text
Task: T003 Add trace and retry-control rendering assertions in tests/TypingNeko.App.Tests/ComponentsTests.cs
Task: T005 Implement retry/resume state in src/TypingNeko.App/Components/Pages/TypingTest.razor.js
Task: T007 Center the typing prompt and style the trace in src/TypingNeko.App/wwwroot/app.css
```

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Verify existing app/test paths (T001), then agree the DOM/data contract (T002).
2. Implement the single P1 story: add component rendering tests and markup/state, JS retry/resume and persistence integration, and centered responsive styles (T003–T007).
3. Run browser validation (T008), then the solution test suite and final spec/contract review (T009–T010).
4. No additional stories or database changes are required.

## Notes

- Every task is a single unchecked checkbox with sequential ID, optional `[P]`, story label only within the story phase, and explicit repository file path(s).
- The accepted behavior changes existing Tab-to-restart semantics: Tab focuses the trace during active practice; Escape restarts. On result, Tab must not restart.
- Only the most recently submitted row is a retry control; any retry suspends/resumes the current target and does not rewind other completed words.
- Follow the UI contract: rows are informational and not individually tabbable; the trace container itself has visible focus styling and keyboard scrolling.
