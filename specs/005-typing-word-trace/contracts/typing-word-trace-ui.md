# UI Behavior Contract: Typing Word Trace

## Surface

- The trace is an informational, ordered list associated with every active typing session that has at least one word, including a one-word session.
- It appears to the side of the active typing prompt on wide screens and remains accessible in a responsive layout on narrow screens. The prompt itself stays horizontally centered in the practice viewport, independent of the trace width.
- It is present during practice and remains visible on the completed result view.
- It does not navigate to arbitrary upcoming words, reorder the sequence, accept keyboard focus per row, or submit typing input. The scrollable trace container itself is keyboard-focusable. Every submitted/completed row is an exception: selecting it starts a retry flow during active normal practice.

## Content and semantics

- Render one row per word in the exact session order, preserving duplicate occurrences as separate rows.
- Expose the session position and word text for each row.
- Distinguish states by more than color alone:
  - **Current**: the word accepting input; expose as the current step (for example `aria-current="step"`).
  - **Completed**: successfully submitted and advanced past; completed rows remain selectable for retry during active normal practice.
  - **Upcoming**: not yet current and not submitted.
  - **Most recently submitted**: an additional marker for the latest accepted correct word; this marker may coexist with the current row during the existing context pause.
- Provide an accessible label for the trace and avoid announcing the entire list on every progress change. Announce concise state changes through an appropriate live status only where useful.

## State and timing

- On session initialization, the first row is current and all remaining rows are upcoming; there is no previous submission marker.
- A correct submission immediately marks the accepted row as most recently submitted. During context lookup and the continue prompt, that row remains the currently displayed prompt/step until the existing advance event runs; do not make the next row appear current prematurely.
- An incorrect attempt does not change current, completed, or most-recently-submitted state.
- On continue, the prior row becomes completed and the next row becomes current.
- After final completion, no row is current, all rows are completed, and the final accepted word remains marked most recently submitted.
- Restart or word-count change initializes the trace from the new session sequence, with no stale states from the previous session.

## Retry interaction

- Every submitted/completed row is selectable during active normal practice. It can be activated by click/tap or, when focused, Enter/Space. Upcoming rows remain informational and do not navigate or enter the Tab order.
- Selecting a submitted/completed row saves the previously current index as the resume target and makes the selected row the temporary typing target for a retry.
- Any partial typed input for the suspended current word is discarded immediately when retry begins; the suspended word resumes with an empty input buffer.
- The retry uses the normal exact-match submission and context flow. An incorrect retry leaves the retry target active.
- After a correct retry is continued, return to the saved current word, clear its input state, retain all other completed progress, and preserve the session ordering. Return keyboard focus to the typing surface.
- If no word is currently active (for example after final session completion), or practice is in loading/context phase, submitted rows do not start a retry.
- Persist the retry as another attempt for the same entry in the existing session; do not alter existing result metric definitions.

## Keyboard interaction

- Pressing Tab while the active typing surface has focus moves focus to the trace container rather than restarting the session.
- While the trace container is focused, native keyboard scrolling (including arrow keys, Page Up/Down, Home, and End where supported) can be used to review the full list. Individual rows are not added as separate Tab stops.
- Pressing Tab while the trace has focus continues normal document focus order; focus is not trapped.
- Pressing Escape from the typing surface or trace restarts the practice session and resets its trace.
- Every submitted/completed row contains a native retry button operable by click/tap, Enter, or Space during active normal practice. Upcoming rows are not interactive.
- The trace container displays a visible focus indicator. Hiding the scrollbar must not hide focus indication or disable pointer, touch, or keyboard scrolling.

## Overflow and responsive behavior

- All rows remain present and reviewable for sequences up to 100 words.
- Bound the trace's height on layouts where needed and allow independent vertical scrolling rather than clipping or omitting rows.
- Smoothly keep the current or recently submitted row in view on session start and progress changes, without stealing focus. Do not repeatedly auto-scroll while the user is reviewing prior entries.
- Showing or updating the trace must not move the typing prompt horizontally away from the viewport center.
- Honor the operating system's reduced-motion preference by using non-smooth automatic scrolling when reduced motion is requested.
- The trace must remain usable without horizontal page overflow on narrow screens.

## Target presentation and matching

- Display the active target in a smaller responsive monospace size than the prior oversized presentation.
- The complete word remains on one line. Long words and narrow viewports use a smaller fitted size rather than wrapping or horizontal scrolling.
- Preserve the target's original capitalization and spelling while rendering.
- Keystroke progress and exact submission are case-insensitive: typing uppercase or lowercase letters can complete a target with matching letters.
- This behavior applies to normal targets and temporary retry targets.

## Non-goals

- Clicking any upcoming or never-submitted row to jump, reorder, or retry it.
- Persisting the trace after the result screen or across sessions/devices.
- Changing attempt recording, context resolution, typing correctness, or practice-session persistence contracts.
