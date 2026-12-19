# Data Model: Typing Word Trace

## Scope

The trace is derived, transient presentation state for the currently active typing session. It does not add persisted domain entities or change the database schema. The ordered session words supplied by the existing practice workflow are authoritative for trace membership and order.

## Entities

### Typing Session Trace

Represents the visible progress projection for one active practice session.

| Field | Type | Description | Validation / rules |
|---|---|---|---|
| `sessionId` | Guid | Identity of the practice session that owns this trace. | Trace updates apply only to the currently initialized session. |
| `words` | Ordered list of `Session Word` | The session sequence as selected for practice. | Preserve source order; length is 1–100 in current UI, with 25/50/100 as maximum-count choices. |
| `currentIndex` | Integer or absent | Index of the word currently accepting input. | In range `[0, words.Count)` while typing; absent after final completion. |
| `lastSubmittedIndex` | Integer or absent | Index of the most recently accepted correct word submission. | Absent before any successful submission; updated only for a correct accepted submission. |
| `resumeIndex` | Integer or absent | The current word to resume after retrying the most recently submitted word. | Set when a retry starts; cleared when returning to the suspended word or restarting the session. |
| `retryIndex` | Integer or absent | Index currently being retried from the most-recently-submitted row. | Only set for a retry of the latest successful submission while another session word is current. |
| `retryMode` | Boolean | Indicates that the displayed typing target is a temporary retry rather than the normal session cursor. | Does not change the normal cursor, completion count, sequence, or prior completed states. |
| `phase` | `typing`, `submitted`, `context`, `completed` | Current high-level phase used to describe progression. | A correct submission enters submitted/context while the submitted row remains current; current position changes only on continue. |

### Session Word

Represents one occurrence in the trace and retains sequence identity even where display text repeats.

| Field | Type | Description | Validation / rules |
|---|---|---|---|
| `index` | Integer | Zero-based position in the session sequence. | Unique within the trace and ordered ascending. |
| `entryId` | Guid | Vocabulary entry identifier. | Comes from the session's selected vocabulary entry. |
| `text` | String | Displayed typing target. | Must match the word sent to the active typing prompt. |
| `status` | `upcoming`, `current`, `completed` | User-facing progression state. | Exactly one current word while a word is accepting input; all rows completed after final completion. |
| `isMostRecentlySubmitted` | Boolean | Marks the latest accepted correct submission. | At most one row true; false for all rows before first success; incorrect attempts do not change it. |

## State transitions

1. **Session start/restart**: Set `currentIndex = 0`, `lastSubmittedIndex = absent`, phase `typing`; first word is current and all others upcoming.
2. **Incorrect submission**: Keep indices, phase, and row states unchanged; show only the existing incorrect-input feedback.
3. **Correct submission**: Set `lastSubmittedIndex = currentIndex`; mark that row as submitted and most recently submitted while it remains current; phase proceeds through context loading/context pause. Do not mark the row completed or advance the current pointer until the user continues.
4. **Continue with words remaining**: Increment `currentIndex`; previous row becomes completed; next row becomes current; all later rows remain upcoming; phase returns to `typing`.
5. **Continue after final word**: Set phase `completed`, leave no current row, mark all rows completed, and retain the final row as most recently submitted.
6. **New session identifier**: Discard prior transient progress and initialize from the new ordered session word list.
7. **Retry most-recently-submitted word**: If a normal current word exists, save its index as `resumeIndex`, set `retryIndex = lastSubmittedIndex`, and set `retryMode = true`; leave the normal `currentIndex`, completed count, and row completion states unchanged. Discard the suspended word's partial input and display the retry word. Record a correct retry through the normal attempt persistence path and resolve its context. Once continued, set `retryMode = false`, restore the suspended normal current index, clear the retry/resume indexes, and start the resumed word with empty input. An incorrect retry leaves retry mode active. If there is no normal current word (including after final completion), do not start a retry.

## Attempt and result accounting

- A retry is recorded as another `PracticeAttempt` for the same practice session and vocabulary entry, using the existing attempt-number sequence.
- Retry attempts do not change the session sequence or distinct words attempted/completed counts. Existing result aggregation remains in effect: accuracy includes all persisted attempts, elapsed time is session wall time, and WPM uses the existing accepted-character calculation.

## Relationships

- One `Typing Session Trace` contains one or more ordered `Session Word` occurrences.
- Each `Session Word` refers to a vocabulary entry in the existing application domain, but the trace itself does not own or persist that entry.
- The current prompt and trace rows are both projections of the same session word sequence.
