# Feature Specification: Typing Word Trace

**Feature Branch**: `005-typing-word-trace`

**Created**: 2026-12-19

**Status**: Draft

**Input**: User description: "As a user, I want to view the last submitted world. -> Add the menu to trace (the redline drawn in image)."

## Clarifications

### Session 2026-12-19

- Q: How should the trace display the session words? → A: Show the full ordered list in a scrollable menu, keep the current or recently submitted word in view, scroll smoothly, and visually hide the scrollbar.
- Q: When should the trace update around the context pause? → A: Mark a correct submission immediately as submitted and most recent, keep it current during the context pause, and advance to the next word only when the user continues.
- Q: Should the trace support keyboard scrolling? → A: Yes; Tab moves focus to the trace for keyboard review, and Escape restarts the practice session.
- Q: What should clicking the most recently submitted word do, and how should the prompt be positioned? → A: Keep the typing prompt centered; clicking the most recently submitted word retries it, then returns to the previously current word and discards any partial input in that word.
- Q: How can the most-recently-submitted word retry be activated? → A: Click/tap, Enter, or Space on the most-recently-submitted row.

## User Scenarios & Testing

### User Story 1 - Trace Words in a Typing Session (Priority: P1)

As a typing-practice user, I want to see the words in my current session and which one I most recently submitted, so that I can track my place and review what I just submitted without losing sight of the current word.

**Why this priority**: Seeing recent progress and the current position reduces disorientation during a multi-word practice session and directly addresses the requested trace menu.

**Independent Test**: Start a session with several words, submit words correctly in order, and verify that the trace identifies the current word and keeps the most recently submitted word visible.

**Acceptance Scenarios**:

1. **Given** a multi-word typing session has started, **When** the user views the practice screen, **Then** a trace menu shows the session words in their practice order and clearly distinguishes the current word from words not yet completed.
2. **Given** the user successfully submits a word and continues past its context step, **When** the next word becomes current, **Then** the submitted word remains visible and marked completed as the most recently submitted word.
3. **Given** the user submits an incorrect attempt, **When** the attempt is rejected, **Then** the trace does not mark that word completed or advance the current-word indicator.
4. **Given** the user completes the final word, **When** the session ends, **Then** the trace shows that all words are completed and does not identify a nonexistent next word as current.
5. **Given** the user correctly submits a word and the context step is shown, **When** the user has not yet continued, **Then** that word is marked as submitted and most recent while remaining the current word in the trace.
6. **Given** the practice session is active, **When** the user presses Tab, **Then** focus moves to the trace so the user can review it with the keyboard; **When** the user presses Escape, **Then** the current practice session restarts.
7. **Given** the user has advanced from a successfully submitted word, **When** the user clicks the most recently submitted word in the trace, **Then** that word becomes the typing target for a retry; after it is correctly submitted and its context step is continued, **Then** practice returns to the word that was current before the retry, with any partial input for that word cleared.
8. **Given** the active practice view displays a typing target, **When** the trace is shown or updated, **Then** the typing target remains horizontally centered in the practice viewport and does not shift to accommodate the trace.

### Edge Cases

- Before the first word is submitted, the trace shows the current word and indicates that there is no previously submitted word.
- Between a correct submission and continuing past its context step, the submitted word is identified as the most recent submission and remains current; the next word is not current yet.
- Retrying the most recently submitted word temporarily suspends the previously current word; after the retry is completed and continued, practice returns to the suspended word with an empty input buffer.
- When the session contains only one word, the trace shows its current and submitted/completed states without implying there are other words.
- When the session contains more words than fit in the visible trace, the user can still find the current and most recently submitted word and review the rest of the sequence through smooth scrolling without a visible scrollbar.
- When a session is restarted, the trace reflects the restarted session's progress rather than stale completion status.

## Requirements

### Functional Requirements

- **FR-001**: The practice experience MUST provide a word-trace menu while any typing session with at least one word is active.
- **FR-002**: The trace MUST display the session's words in the order they are presented for practice.
- **FR-003**: The trace MUST distinguish the current word, completed words, and words not yet completed.
- **FR-004**: After a word is successfully submitted, the trace MUST immediately mark it as submitted and most recent; it MUST remain current during the context pause, then become completed and allow the next word to become current only after the user continues.
- **FR-005**: An unsuccessful attempt MUST NOT be shown as a completed word or advance the current-word indicator.
- **FR-006**: The trace MUST indicate when there is no previously submitted word and when all session words have been completed.
- **FR-007**: The user MUST be able to review every word in the full ordered trace when the sequence exceeds the available display space; the trace MUST keep the current or most recently submitted word in view as progress advances.
- **FR-008**: Restarting or beginning a different session MUST update the trace to match that session and its progress.
- **FR-009**: The trace MUST remain consistent with the words and completion state shown by the typing experience throughout the session.
- **FR-010**: Scrolling the trace MUST be smooth and its scrollbar MUST be visually hidden without disabling scrolling.
- **FR-011**: The trace MUST be keyboard-focusable and keyboard-scrollable; pressing Tab from the active typing surface MUST move focus to the trace rather than restarting the session, and pressing Escape MUST restart the current practice session.
- **FR-012**: The active typing target MUST remain horizontally centered in the practice viewport when the trace is present or changes state.
- **FR-013**: The most recently submitted trace row MUST be operable by click/tap, Enter, and Space to retry that word. After the retry is successfully submitted and continued, the system MUST return to the previously current word and clear any partial input that word had before the retry; retrying MUST NOT undo completed progress or reorder the session.

### Key Entities

- **Typing Session**: An ordered set of words the user is practicing, along with the session's progress.
- **Session Word**: One occurrence of a word in the session sequence, with a state of upcoming, current, or completed.
- **Most Recently Submitted Word**: The latest session word the user successfully submitted; absent until the first successful submission. It can remain the current word while the context pause is shown.

## Success Criteria

### Measurable Outcomes

- **SC-001**: In usability testing, at least 90% of users can identify the current word and most recently submitted word within 5 seconds of viewing an active session.
- **SC-002**: The trace reflects each successful submission and current-word change within 1 second, with no incorrect attempts represented as completed.
- **SC-003**: Users can review the full sequence and locate the current and most recently submitted word in sessions of 25, 50, and 100 words.
- **SC-004**: In usability testing, at least 90% of users correctly understand the trace states before, during, and after completing a session.
- **SC-005**: Showing or updating the trace does not change the horizontal center position of the active typing target.
- **SC-006**: Users can retry the most recently submitted word and resume the prior current word without losing or repeating any other completed words.

## Assumptions

- "World" in the request means "word" in the context of the typing-practice experience.
- The requested redline refers to a visible word-trace menu beside the practice prompt, showing ordered session words and progress states; the prompt remains centered independently of the trace.
- A word counts as submitted for the trace when the typing experience accepts it as successfully completed; failed attempts remain associated with the current word.
- The trace is an in-session progress aid and does not need to preserve its state after the session ends or across visits.
- The trace is informational except that the most recently submitted word can be selected to retry it; other past or upcoming words do not navigate or alter practice progress.

## Out of Scope

- Persisting word-trace history across sessions or devices.
- Changing the order of words or jumping to any word other than retrying the most recently submitted word through the trace.
- Adding definitions, translations, or other vocabulary-learning content to the trace.
