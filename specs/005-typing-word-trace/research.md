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

## Decision 5: Keep the typing target viewport-centered and retry every submitted word

- **Decision**: Lay out the prompt in a viewport-centered region that does not shift when the side trace appears or changes size. Make every submitted/completed row a retry control operable by click/tap, Enter, and Space while normal practice is active. When selected, suspend the current word and its index, discard its partial input, practice the selected submitted/completed word through the existing success/context flow, then resume the suspended word with an empty input buffer. Preserve every other completed row and the original session order. Do not retry during context/loading or from the final completed result.
- **Rationale**: The screenshot/request specifies that the target word remains centered despite the side menu. Allowing any submitted/completed word to be retried offers a direct, understandable correction loop without arbitrary navigation or replaying all later completed words. Preserving an explicit resume index avoids silently changing session order and makes partial-input handling deterministic.
- **Alternatives considered**: Rewind the whole session and mark later words upcoming (repeats completed work); retry a word without changing target (would not actually allow typing it again); allow any row click to navigate (conflicts with the established scope); move the prompt with a simple two-column layout (does not keep it at viewport center).
- **Workspace evidence**: Prompt and trace are siblings in `src/TypingNeko.App/Components/Pages/TypingTest.razor`; client progression and typed buffer are in `src/TypingNeko.App/Components/Pages/TypingTest.razor.js`; stage styles are in `src/TypingNeko.App/wwwroot/app.css`.

## Decision 6: Model retry as a temporary side path without moving session progress

- **Decision**: Keep the normal practice cursor, completion count, and ordered word list unchanged during a retry. Store the retry target and suspended current index/partial input separately. Show the retry word using the existing typing/context UI, and after correct retry continuation restore the suspended index with an empty input buffer. Update trace state from explicit status/identity rather than deriving completion solely from a temporarily changed cursor. Render native retry buttons for every submitted/completed row during active normal practice and restore focus to the typing surface when retry starts.
- **Rationale**: The existing trace derives status from `currentIndex`, while client input and progression are owned in JavaScript. Rewinding that index would incorrectly uncomplete earlier rows or distort progress counts. A separate retry mode preserves session state, and a native button supplies the required pointer and keyboard activation accessibly.
- **Alternatives considered**: Temporarily move the normal cursor backward (can corrupt status/counts and sequence progression); create a new persisted practice session (breaks in-session retry semantics); custom click-only list items (inaccessible to keyboard users).
- **Workspace evidence**: `src/TypingNeko.App/Components/Pages/TypingTest.razor.js`; `src/TypingNeko.App/Components/Pages/WordTrace.razor`; `src/TypingNeko.App/Components/Pages/TypingTest.razor`.

## Decision 7: Preserve existing attempt recording and session metrics for retries

- **Decision**: Record a retry using the existing attempt persistence path for the same session and vocabulary entry. Let the existing attempt-number sequence include retry attempts, and preserve the current metric semantics: WPM continues to reflect the accepted typing stream, elapsed time remains session wall time, words attempted/completed remain distinct-entry counts, and accuracy continues to average all stored attempt rows.
- **Rationale**: The retry is a real additional practice attempt and the existing domain/service already models multiple numbered attempts per vocabulary entry. Reusing the established persistence path keeps context resolution gated on a persisted exact attempt and avoids feature-specific data/schema changes. Explicitly retaining current metric behavior avoids silently redefining results as part of this UI feature.
- **Alternatives considered**: Exclude retries from attempt history or metrics (would require a new persistence distinction); restart the session to retry (breaks resume semantics); alter metric definitions for this feature (unrelated reporting change).
- **Workspace evidence**: `SubmitAttemptAsync` and `CompleteAsync` in `src/TypingNeko.Application/Services/PracticeSessionService.cs`; persistence queue and context sequencing in `src/TypingNeko.App/Components/Pages/TypingTest.razor.js`.

## Decision 8: Validate with bUnit and existing .NET test suite, supplemented by manual browser checks

- **Decision**: Add focused component tests for ordered sequence rendering, initial/final states, retry affordances on every submitted/completed row, and accessibility markup. Validate live JS transitions, retry/resume with partial input reset, unchanged sequence/count/completions, persistence before context, retry attempt numbering/metric semantics, returned focus, viewport-centered prompt, Tab focus transfer and continuation, Escape restart from typing and trace focus, smooth auto-scroll, hidden scrollbar, and reduced-motion behavior in a browser; use `dotnet test TypingNeko.slnx` as the broad regression gate. Do not introduce a new browser automation dependency solely for this feature.
- **Rationale**: The app test project already uses xUnit and bUnit, but no JavaScript/browser test harness was found. Component rendering can be verified without a new dependency, while actual focus, keyboard scrolling, smooth scrolling, and scrollbar behavior require browser validation.
- **Alternatives considered**: Add a new Playwright or JS test stack (new setup/dependency burden not justified by this focused UI behavior); test only backend services (does not verify trace UI or client progression).
- **Workspace evidence**: `tests/TypingNeko.App.Tests/TypingNeko.App.Tests.csproj`; `tests/TypingNeko.App.Tests/ComponentsTests.cs`; `README.md` documents `dotnet test TypingNeko.slnx`.

## Decision 9: Scale the target to fit and compare text case-insensitively

- **Decision**: Render the target in a smaller responsive monospace size, prevent wrapping and horizontal overflow, and measure or scale the target as needed so the complete word fits within the viewport. Preserve the original target spelling and capitalization for display. For keystroke progress and exact submission, compare typed text against target text using case-folded or locale-independent lowercase normalization, including retry targets.
- **Rationale**: The requested visual is smaller than the prior oversized target and must not split a whole word such as "evidence" across lines. Matching case-insensitively accepts practical keyboard input without changing the word shown to the user.
- **Alternatives considered**: CSS-only clamping or ellipsis (hides part of the target); allowing wrap (splits the whole word and recreates the reported issue); horizontal scrolling (unnecessary and disrupts centered practice); submitting only after forcing all typed text to exact display case (unfriendly and contrary to the requirement).
- **Workspace evidence**: `mountCurrentWord` builds target letter spans in `src/TypingNeko.App/Components/Pages/TypingTest.razor.js`; `.single-word` controls target layout and font in `src/TypingNeko.App/wwwroot/app.css`; submission currently compares `session.typedWord !== wordObj.text` in the same JS module.

## Clarifications resolved

- There is no unknown external API or persistence dependency: the trace is client-session presentation state.
- Current word count options are 25, 50, and 100 as maximum sequence lengths; if fewer vocabulary entries are available, the existing session sequence is shorter.
- The current success flow has a context pause between correct submission and advancement; the trace marks the accepted row immediately but holds the current position through that pause.
- Tab focuses the trace from the typing surface; Tab from the trace continues normal document focus order. Escape restarts from typing or trace focus. Existing Tab-to-restart behavior in typing and result state must be removed/replaced.
- The scrollbar is visually hidden but scrolling remains operable by keyboard, pointer, or touch; automatic movement occurs only on session start/progress changes and honors reduced-motion preferences.
- The prompt is centered independently of the trace. Every submitted/completed row is clickable to retry during active normal practice; retry suspends/resumes the prior current word and clears that word's partial input, without rewinding other completed words.
- A retry is a separate transient mode; the normal cursor, completion count, sequence, and prior completed statuses do not rewind. The retry uses existing persisted attempt/context flow; current WPM, elapsed time, word-count, and accuracy aggregation semantics remain unchanged.
- The app targets .NET 10 with Blazor Interactive Server and local SQLite / configurable PostgreSQL storage, but this feature changes neither persistence nor schema.

## Main target and case-matching decisions

- The main target is smaller and responsively scaled to remain completely visible on one line, with no wrapping or horizontal scrolling, across desktop, tablet, and mobile widths.
- Typed input matches the target case-insensitively for normal and retry submissions, while the original target capitalization remains displayed.
