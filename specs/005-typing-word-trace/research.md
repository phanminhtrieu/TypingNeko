# Research: Typing Word Trace

## Decision 1: Keep live trace progression in the existing browser session

- **Decision**: Render the trace words in the Blazor page from its ordered `testWords` collection, then let the existing JavaScript practice module update each trace row as the client-owned session advances. Use the same `currentIndex`, submission, and advance transitions already governing the typing prompt. Do not introduce a database entity, service, or new API for transient trace status.
- **Rationale**: The session order already originates in the Blazor component and is sent to the browser; keyboard input, current index, completed count, context pause, and advancement are owned in JavaScript. Updating a small trace DOM surface in the same transitions avoids per-keystroke server round trips and keeps the trace consistent with the prompt.
- **Alternatives considered**: Move all progression into component/server state (extra circuit callbacks and rerenders); let JS generate all trace markup (duplicates presentation and accessibility structure); persist trace state (outside the in-session scope).
- **Workspace evidence**: `src/TypingNeko.App/Components/Pages/TypingTest.razor`; `src/TypingNeko.App/Components/Pages/TypingTest.razor.js`.

## Decision 2: Separate current, accepted submission, and completed states

- **Decision**: Model trace row states as upcoming, current, and completed, with a separate most-recently-submitted marker. A correct submission immediately marks the current row as submitted/recent while retaining its current state during the context step; it becomes completed and the current pointer advances only when the user continues. Incorrect submissions leave all trace states unchanged. After the final continue, all rows are completed, the final row remains most recent, and there is no current row.
- **Rationale**: The actual practice flow marks a word correct, persists it, resolves context, then waits for Space/Enter before moving to the next word. An explicit submitted marker avoids claiming that the next upcoming word is already current during this pause and fulfills the need to identify the last submitted word.
- **Alternatives considered**: Advance the trace at correct submission (misaligns it with the visible prompt/context pause); mark only after continue (does not promptly show the last submitted word); track attempt history and errors (not requested).
- **Workspace evidence**: `submitCurrentWord`, `revealCurrentContext`, and `advanceCurrentWord` in `src/TypingNeko.App/Components/Pages/TypingTest.razor.js`.

## Decision 3: Use an accessible ordered-list UI with keyboard-operable hidden-scrollbar overflow

- **Decision**: Present a labelled ordered list in a vertically scrollable trace container beside the typing prompt on wide layouts and reposition it for narrow layouts. Keep every row available for sequences up to 100 words. Visually hide the scrollbar while preserving native scrolling; make the container itself keyboard-focusable with a visible focus indicator, not each row. Tab from the typing surface focuses the trace, normal Tab traversal continues from the trace, and Escape restarts practice from either surface. Use non-color state semantics and scroll the current/recent row into view only when progress changes, without stealing focus. Respect reduced-motion preferences by disabling smooth motion when requested.
- **Rationale**: The requested image depicts a vertical side menu. A focusable scroll container and native keyboard scrolling allow review without making each word a fake navigation control. A hidden scrollbar must not obscure focus indication or remove scrolling functionality. Progress-triggered auto-scroll keeps the active/recent entry visible while allowing users to inspect earlier words.
- **Alternatives considered**: Clickable navigation or individually tabbable rows (out of scope and noisy); a clipped list with only nearby words (fails full-sequence review); virtualization (unnecessary for at most 100 rows and complicates review); visible scrollbar (not the user's selected appearance); color-only state/focus signals (inaccessible); always forcing the current entry into view (would prevent keyboard review of earlier entries).
- **Workspace evidence**: Existing responsive styles and typing surface are in `src/TypingNeko.App/wwwroot/app.css`.

## Decision 4: Keep a completed trace in the result view and reset on session replacement

- **Decision**: Keep the sequence visible in the completion/result state with all words completed and the last submission highlighted. Reset row statuses whenever a new session starts or a new word-count selection starts a session.
- **Rationale**: The specification explicitly requires an all-complete final trace and a fresh trace on restart. The current component replaces the active typing surface with the result view, so an explicit result-state trace is needed to meet that behavior.
- **Alternatives considered**: Hide the trace on completion (violates final-state requirement); preserve old trace on restart (stale state); persist the trace for later visits (out of scope).
- **Workspace evidence**: Result branch and `RestartAsync` in `src/TypingNeko.App/Components/Pages/TypingTest.razor`.

## Decision 5: Validate with bUnit and existing .NET test suite, supplemented by manual browser checks

- **Decision**: Add focused component tests for ordered sequence rendering, initial/final states, and accessibility markup. Validate live JS transitions, Tab focus transfer and continuation, Escape restart from typing and trace focus, smooth auto-scroll, hidden scrollbar, and reduced-motion behavior in a browser; use `dotnet test TypingNeko.slnx` as the broad regression gate. Do not introduce a new browser automation dependency solely for this feature.
- **Rationale**: The app test project already uses xUnit and bUnit, but no JavaScript/browser test harness was found. Component rendering can be verified without a new dependency, while actual focus, keyboard scrolling, smooth scrolling, and scrollbar behavior require browser validation.
- **Alternatives considered**: Add a new Playwright or JS test stack (new setup/dependency burden not justified by this focused UI behavior); test only backend services (does not verify trace UI or client progression).
- **Workspace evidence**: `tests/TypingNeko.App.Tests/TypingNeko.App.Tests.csproj`; `tests/TypingNeko.App.Tests/ComponentsTests.cs`; `README.md` documents `dotnet test TypingNeko.slnx`.

## Clarifications resolved

- There is no unknown external API or persistence dependency: the trace is client-session presentation state.
- Current word count options are 25, 50, and 100 as maximum sequence lengths; if fewer vocabulary entries are available, the existing session sequence is shorter.
- The current success flow has a context pause between correct submission and advancement; the trace marks the accepted row immediately but holds the current position through that pause.
- Tab focuses the trace from the typing surface; Tab from the trace continues normal document focus order. Escape restarts from typing or trace focus. Existing Tab-to-restart behavior in typing and result state must be removed/replaced.
- The scrollbar is visually hidden but scrolling remains operable by keyboard, pointer, or touch; automatic movement occurs only on session start/progress changes and honors reduced-motion preferences.
- The app targets .NET 10 with Blazor Interactive Server and local SQLite / configurable PostgreSQL storage, but this feature changes neither persistence nor schema.
