# Feature Specification: Practice Input Focus

**Feature Branch**: `009-practice-input-focus`

**Created**: 2026-12-21

**Status**: Draft

**Input**: User description: "As a user, i want to type immediately when the main word appeared. But when redirect from somewhere to practice screen, the main word is unfocused and have to click it and type. Example: click start on dashboard -> choose the room -> main word display but unfocused."

## User Scenarios & Testing

### User Story 1 - Start Typing Immediately (Priority: P1)

As a learner entering a practice session, I want the typing target to be ready for keyboard input as soon as it appears, so I can begin practicing without an extra click.

**Why this priority**: Requiring a separate click interrupts the practice flow at its most important moment and makes the learner believe typing is unavailable.

**Independent Test**: From the dashboard, start practice, choose a room, and verify that after the first practice word appears, typing its characters begins the normal practice interaction without clicking the word or another typing control.

**Acceptance Scenarios**:

1. **Given** a learner starts practice from the dashboard and chooses a room, **When** the first practice word appears, **Then** the typing target is ready to receive keyboard input without an additional pointer action.
2. **Given** a learner enters practice through any existing room or daily-practice entry point, **When** an active practice word appears, **Then** the learner can type its first character immediately and receive the existing typing feedback.
3. **Given** a learner is continuing an active session and the next word appears, **When** focus was still on the typing interaction, **Then** the next word is ready for typing without requiring a new click.
4. **Given** a learner intentionally moves focus to another practice control, **When** the practice view updates, **Then** focus is not unexpectedly taken away from that control.
5. **Given** practice cannot accept input because the session is empty, loading, or complete, **When** the practice view is displayed, **Then** no unavailable typing target is presented as ready for input.

### Edge Cases

- The learner reaches practice through different routes, including dashboard-to-room selection and daily-practice navigation: each route makes an active typing target ready on entry.
- The practice view renders before its first word is available: focus is applied when an active target becomes available, not to an absent or stale target.
- The learner deliberately focuses a different control during practice: automatic focus management does not disrupt that interaction.
- A session ends or contains no practice items: the system does not suggest that typing can begin.
- The learner's keyboard input begins immediately after the word appears: the first character is handled by the existing typing behavior and is not lost.

## Requirements

### Functional Requirements

- **FR-001**: When an active practice word is first presented after the learner enters a practice session, the typing interaction MUST be ready to receive keyboard input without a separate click.
- **FR-002**: The requirement in FR-001 MUST apply to all existing navigation paths into practice, including choosing a room after starting from the dashboard.
- **FR-003**: When a new word is presented during an ongoing session, the typing interaction MUST remain ready for input if the learner had not intentionally moved focus elsewhere.
- **FR-004**: The learner's first keystroke after an active word appears MUST be handled by the existing typing behavior and MUST NOT be lost due to the transition into practice or between words.
- **FR-005**: Automatic focus management MUST NOT unexpectedly move focus away from a different practice control that the learner deliberately selected.
- **FR-006**: The practice view MUST NOT direct focus to an unavailable typing interaction when no active word can be entered, including while loading, when the session has no items, or after completion.
- **FR-007**: The typing interaction MUST remain identifiable and operable using the existing keyboard and assistive-technology interaction patterns.

### Key Entities

- **Practice Session**: An active sequence of words presented for a learner to type.
- **Typing Target**: The currently presented word and its associated keyboard-entry interaction.
- **Practice Entry Path**: An existing navigation flow that takes a learner from another screen into a practice session.

## Success Criteria

### Measurable Outcomes

- **SC-001**: In all acceptance tests of existing practice entry paths, an active typing target is ready when its first word appears, with no extra click required.
- **SC-002**: In all transition tests, the first keystroke after an active word appears is processed by the existing typing behavior, with no lost characters.
- **SC-003**: At least 90% of learners in usability testing can begin typing the first word within two seconds of it appearing without assistance.
- **SC-004**: In all focus-management tests, an intentionally selected non-typing control retains focus when the practice view updates, and unavailable sessions do not expose a typing target as ready.
- **SC-005**: Learners can still identify and operate the typing interaction with keyboard navigation and assistive technology.

## Assumptions

- The existing practice experience already provides a keyboard-entry interaction and typing feedback; this feature changes when that interaction is ready, not how words are scored or accepted.
- “Immediately when the main word appeared” means as soon as an active word is available for practice, including after entry navigation and when advancing through an ongoing session.
- Existing practice routes, session rules, word ordering, typing feedback, and completion behavior remain unchanged.
- If a learner intentionally moves to another control during practice, preserving that interaction takes precedence over automatically returning focus to typing.

## Out of Scope

- Changing the words presented, how answers are matched, or how practice is scored.
- Changing room selection, daily-practice scheduling, or navigation destinations.
- Redesigning the typing screen or adding new practice controls.