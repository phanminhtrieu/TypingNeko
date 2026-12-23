# Feature Specification: Post-Round Word Retry

**Feature Branch**: `015-post-round-word-retry`

**Created**: 2026-12-23

**Status**: Draft

**Input**: User description: "I want to retry the not understand word after finish a round. The flow is type -> finish -> show the context + decide to put this word to retry/not retry list. Can use the key arrow \"<-\" and \"->\" in the key board. Have to press two time - first time is select, second time is confirm. The supplied two-option design is a visual reference; align it with the existing TypingNeko system design. After finish a raw round, start the retry list if at least 1 word was added; when no more words remain in the retry list, the round can finish."

## User Scenarios & Testing

### User Story 1 - Mark Words for Another Round (Priority: P1)

As a learner, after I finish typing a word and review its context, I want to decide whether I understood it so that words I did not understand can be practiced again after the current round.

**Why this priority**: Collecting deliberate retry choices during the normal practice flow is the core value of this feature.

**Independent Test**: Complete a multi-word practice round, mark at least one word for retry and another not for retry, then verify only the marked word appears in the follow-up round after the initial round ends.

**Acceptance Scenarios**:

1. **Given** a word has been typed correctly, **When** its completed-word context is shown, **Then** the learner can review the context first; **When** they press Space, **Then** the two choices “Retry” and “Not retry” appear centered in a modal overlay while the rest of the practice screen is blurred.
2. **Given** the decision overlay opens with “Not retry” selected by default, **When** the learner presses the right arrow, **Then** that choice is confirmed and practice advances without adding the word to the retry list.
3. **Given** the learner presses the left arrow while “Not retry” is selected, **Then** “Retry” becomes selected but is not confirmed; **When** they press the left arrow again, **Then** Retry is confirmed and practice advances.
4. **Given** the learner has selected one choice, **When** they press the arrow for the other choice, **Then** selection moves without confirmation; pressing the newly selected choice's arrow again or pressing Space confirms it.
5. **Given** the learner confirms a choice for a completed word, **When** another initial-round word remains, **Then** that next word becomes current and the completed word's context and selection prompt are dismissed.
6. **Given** the learner completes the initial round with one or more words marked for retry, **When** the round ends, **Then** a follow-up round contains each marked word once and no unmarked word.
7. **Given** the learner completes the initial round without marking any words, **When** the round ends, **Then** no empty retry round is started and the existing completion summary is shown.
8. **Given** the learner reaches the retry round, **When** they correctly complete its words, **Then** practice ends with the normal completion summary and does not create another retry round.

### User Story 2 - Make a Clear, Reversible Choice (Priority: P2)

As a learner, I want the two choices to be easy to distinguish and confirm, so that a single accidental key press does not silently determine whether a word is repeated.

**Why this priority**: The explicit select-then-confirm interaction reduces accidental queue changes while keeping the flow keyboard-friendly.

**Independent Test**: During a completed-word decision, select each choice, switch between choices before confirming, and confirm using keyboard and pointer/touch controls.

**Acceptance Scenarios**:

1. **Given** the learner has advanced from the context by pressing Space and the centered decision overlay is open, **Then** Not retry is selected by default and pressing the right arrow confirms it.
2. **Given** one choice is selected, **When** the learner presses the other arrow or selects the other card, **Then** selection moves without committing; pressing the matching arrow again, Space, or the on-screen confirmation action confirms the choice.
3. **Given** a choice is selected, **When** the learner activates the centered on-screen confirmation action, **Then** the selected choice is confirmed and practice advances exactly once.
4. **Given** the decision is open, **When** the learner uses a pointer or touch input, **Then** they can select and confirm a choice without using arrow keys.
5. **Given** a decision is already confirmed or the next word is loading, **When** an additional arrow or confirmation input arrives, **Then** the completed word is not added more than once and practice does not skip a word.

### Edge Cases

- A session contains one word: its decision is offered, and confirming Retry starts a one-word follow-up round; confirming Not retry shows the normal summary.
- The learner marks every initial-round word for retry: each appears exactly once in the follow-up round.
- The learner marks no initial-round words for retry: the existing completion summary appears with no empty round.
- The learner changes their selection before confirming: only the finally confirmed choice is applied.
- The learner attempts to confirm before selecting a choice: no choice is applied and practice does not advance.
- The learner retries a word and enters the follow-up round: retry words are presented in their original practice order and cannot be queued for an additional round.
- The practice context is unavailable or still loading: the existing context loading/fallback behavior remains available and the learner can still make a choice once the completed-word decision is ready.
- The learner restarts or leaves the session before finishing: pending retry selections are discarded and do not leak into another session.
- Daily Practice and regular practice both use the same word decision flow; daily assignment completion and its existing rules remain intact.
- Rapid repeated key presses or simultaneous keyboard and pointer actions confirm at most one decision for a word.

## Requirements

### Functional Requirements

- **FR-001**: After each word is correctly completed during the initial round, the system MUST first show its existing source context; only after the learner presses Space MUST it show the Retry/Not retry decision.
- **FR-002**: The completed-word decision MUST NOT appear before a correct completion and MUST preserve the existing context content and completion feedback.
- **FR-003**: The decision overlay MUST initially select Not retry; pressing Space MUST confirm the currently selected choice.
- **FR-004**: The left arrow MUST select Retry and the right arrow MUST select Not retry. If the pressed arrow matches the already selected choice, it MUST confirm that choice; otherwise, it MUST only change selection.
- **FR-005**: Pressing the opposite arrow or selecting the opposite card MUST move selection without confirming; the learner MUST confirm the newly selected choice with its matching arrow, Space, or the visible confirmation action.
- **FR-006**: The decision MUST appear as a centered modal overlay that visually blurs the practice screen behind it and MUST also be operable using visible pointer/touch controls, with a choice-selection action distinct from its confirmation action.
- **FR-007**: A word MUST be added to the current session's retry list only after Retry is confirmed; confirming Not retry MUST leave it out of that list.
- **FR-008**: Confirming a decision MUST advance to the next initial-round word, or finish the initial round when there are no remaining words, exactly once.
- **FR-009**: After the initial round, the system MUST start one follow-up round if and only if the retry list contains words; that round MUST contain each selected word exactly once in its original practice order.
- **FR-010**: Words in the follow-up retry round MUST NOT create another retry round; after its completion, the system MUST show the existing session completion summary.
- **FR-011**: When no words are selected for retry, the system MUST proceed directly to the existing session completion summary without an empty round.
- **FR-012**: Retry selections MUST be limited to the active session and MUST be discarded when that session is restarted, abandoned, or completed.
- **FR-013**: The feature MUST work in regular and Daily Practice sessions without changing their existing word eligibility, assignment completion, context, or summary rules.
- **FR-014**: The choice presentation MUST follow TypingNeko's existing visual language and remain readable and operable at supported viewport sizes without shifting or obscuring the typing prompt, context, or essential controls.
- **FR-015**: Keyboard, pointer, or touch input received while a decision is being confirmed or practice is advancing MUST NOT cause duplicate selection, skipped words, or duplicate retry entries.

### Key Entities

- **Practice Round**: One pass through a set of words in a practice session; a session may contain the initial round and at most one follow-up retry round.
- **Retry Selection**: The confirmed per-word decision made after the learner completes a word in the initial round.
- **Retry List**: The ordered, session-scoped set of words confirmed for practice in the follow-up round.
- **Completed-Word Decision**: The transient state combining the completed word's existing context with an unconfirmed or confirmed Retry/Not retry choice.

## Success Criteria

### Measurable Outcomes

- **SC-001**: In all acceptance tests, each correctly completed initial-round word presents its context and Retry/Not retry decision before practice advances.
- **SC-002**: In all keyboard acceptance tests, Not retry is selected by default; Right Arrow confirms that default, Left Arrow selects Retry, and a subsequent Left Arrow or Space confirms Retry.
- **SC-003**: In all acceptance tests, the follow-up round contains exactly the confirmed retry words, once each, in their original order, and contains no unselected words.
- **SC-004**: In all acceptance tests, no retry selections go directly to the existing summary, and retry words do not trigger a further retry round.
- **SC-005**: At least 90% of learners can correctly explain the selected choice and how to confirm it within five seconds of seeing the decision.
- **SC-006**: At least 90% of first-time learners can complete a session with one retry selection using keyboard input alone without assistance.
- **SC-007**: In regular and Daily Practice tests, existing context, session summary, daily assignment completion, and non-retry session behavior remain unchanged apart from the added decision and optional retry round.
- **SC-008**: Across representative desktop, tablet, and mobile viewports, the centered modal choices and their confirmations remain readable and operable, the background practice screen is visibly blurred while the modal is open, and the typing prompt/context layout is not shifted.

## Assumptions

- “Finish a round” means completing the current pass through all words in an active practice session; words marked Retry are practiced in one follow-up pass after that initial pass.
- The retry list is temporary and scoped to the current session. It is not a permanent learner list and is discarded on restart, abandonment, or completion.
- Words in the follow-up round are not offered another retry decision, preventing repeated or unbounded rounds.
- Existing source context remains the context shown after a correct word completion; the choice is added to that completed-word pause rather than replacing context with a separate screen.
- Not retry is selected when the overlay opens. Right Arrow confirms that default; Left Arrow switches to Retry and a subsequent Left Arrow confirms it. Space also confirms the active selection. Pointer/touch users can select a card and confirm with one centered action.
- The supplied HTML is interaction and composition guidance only. The finished choice presentation uses the existing TypingNeko visual design rather than introducing a separate visual system.
- Existing session word order, typing validation, accuracy, progress, and session summaries continue to operate as they do today, except that an optional retry round occurs before the final summary.

## Out of Scope

- Persisting a retry list across sessions, devices, or separate practice visits.
- Repeating retry words indefinitely or allowing them to create further retry rounds.
- Changing word selection, vocabulary eligibility, typing correctness rules, source context, or session scoring.
- Adding a permanent “not understood” vocabulary status or a learner-managed retry-list screen.