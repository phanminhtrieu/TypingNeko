# UI Behavior Contract: Typing Word Trace

## Surface

- The trace is an informational, ordered list associated with every active typing session that has at least one word, including a one-word session.
- It appears alongside the active typing prompt on wide screens and remains accessible in a responsive layout on narrow screens.
- It is present during practice and remains visible on the completed result view.
- It does not navigate, reorder words, accept keyboard focus per row, or submit typing input. The scrollable trace container itself is keyboard-focusable.

## Content and semantics

- Render one row per word in the exact session order, preserving duplicate occurrences as separate rows.
- Expose the session position and word text for each row.
- Distinguish states by more than color alone:
  - **Current**: the word accepting input; expose as the current step (for example `aria-current="step"`).
  - **Completed**: successfully submitted and advanced past.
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

## Keyboard interaction

- Pressing Tab while the active typing surface has focus moves focus to the trace container rather than restarting the session.
- While the trace container is focused, native keyboard scrolling (including arrow keys, Page Up/Down, Home, and End where supported) can be used to review the full list. Individual rows are not added as separate Tab stops.
- Pressing Tab while the trace has focus continues normal document focus order; focus is not trapped.
- Pressing Escape from the typing surface or trace restarts the practice session and resets its trace.
- The trace container displays a visible focus indicator. Hiding the scrollbar must not hide focus indication or disable pointer, touch, or keyboard scrolling.

## Overflow and responsive behavior

- All rows remain present and reviewable for sequences up to 100 words.
- Bound the trace's height on layouts where needed and allow independent vertical scrolling rather than clipping or omitting rows.
- Smoothly keep the current or recently submitted row in view on session start and progress changes, without stealing focus. Do not repeatedly auto-scroll while the user is reviewing prior entries.
- Honor the operating system's reduced-motion preference by using non-smooth automatic scrolling when reduced motion is requested.
- The trace must remain usable without horizontal page overflow on narrow screens.

## Non-goals

- Clicking a row to jump to it, reorder it, or repeat it.
- Persisting the trace after the result screen or across sessions/devices.
- Changing attempt recording, context resolution, typing correctness, or practice-session persistence contracts.
