# Feature Specification: Hypothesis Room Vocabulary Sync

**Feature Branch**: `002-hypothesis-room-sync`  
**Created**: 2026-12-15  
**Status**: Draft

## User Scenarios & Testing

### User Story 1 - View Joined Hypothesis Rooms (Priority: P1)

As a learner, I want to see the Hypothesis rooms I have joined on my dashboard so that I can tell which room's vocabulary I am working with.

**Why this priority**: Learners need a clear view of their available vocabulary sources before they can choose one to sync or practice.

**Independent Test**: With a connected Hypothesis account that belongs to multiple rooms, open the dashboard and verify that each joined room is listed with its identity and room-specific vocabulary and sync information.

**Acceptance Scenarios**:

1. **Given** the learner belongs to one or more Hypothesis rooms, **When** the learner opens the dashboard, **Then** each joined room is shown as a distinct choice.
2. **Given** the learner belongs to no rooms, **When** the learner opens the dashboard, **Then** the dashboard explains that no joined rooms are available and does not imply that vocabulary was synced.
3. **Given** a room has previously been synced, **When** the learner views the dashboard, **Then** the room's own sync status and vocabulary count are shown separately from other rooms.

### User Story 2 - Sync One Room (Priority: P1)

As a learner, I want to sync a room on its own so that I can choose which room's words to bring into my practice vocabulary without importing every room at once.

**Why this priority**: Room-by-room control is the central need; rooms can contain different words and learners may not want all of them in one vocabulary set.

**Independent Test**: Choose one of two joined rooms and sync it. Verify that only that room's vocabulary and sync status change, while the other room remains unchanged.

**Acceptance Scenarios**:

1. **Given** multiple rooms are listed, **When** the learner requests sync for one room, **Then** only that room is synchronized and the selected room is clearly identified during the operation.
2. **Given** one room has vocabulary and another does not, **When** the learner syncs the vocabulary room, **Then** its words are added only to that room's vocabulary and the other room's state is unchanged.
3. **Given** a room sync succeeds, finds no matching words, or fails, **When** the operation completes, **Then** the outcome is reported for that room without changing another room's status or words.
4. **Given** several rooms are available, **When** the learner views the dashboard, **Then** there is no action that syncs all rooms together.

### User Story 3 - Practice Words from a Chosen Room (Priority: P2)

As a learner, I want to review and practice words from a specific room so that words from separate rooms do not get mixed unintentionally.

**Why this priority**: Room separation is useful only if it is preserved when the learner uses imported vocabulary.

**Independent Test**: Sync two rooms containing different words, choose one room for vocabulary review or practice, and verify that only that room's words are available in that context.

**Acceptance Scenarios**:

1. **Given** two rooms contain different vocabulary, **When** the learner opens vocabulary or starts practice from one room, **Then** only words belonging to the selected room are shown or used.
2. **Given** the same word appears in more than one room, **When** the learner views each room separately, **Then** the word remains associated with each room and is not removed from one room by changes to the other.
3. **Given** the learner has not synced the selected room or it has no vocabulary, **When** the learner tries to practice from it, **Then** the learner sees a room-specific empty state and guidance to sync or add vocabulary.

## Edge Cases

- The learner has no joined rooms, or room membership cannot currently be retrieved: the dashboard distinguishes an empty membership list from a temporary retrieval failure.
- A room name is missing or changes: the room remains identifiable and its previously imported vocabulary remains associated with it.
- A room sync is repeated: words are not duplicated within that room.
- A word occurs in multiple rooms: its presence, removal, and sync state are independent in each room.
- A room sync fails or is interrupted: the last successful vocabulary for that room remains available, and other rooms remain unaffected.
- The learner leaves a room: the dashboard no longer offers it as a joined room; historical practice results remain available, and previously imported words are not silently reassigned to another room.
- The learner starts a practice session after switching rooms: the session uses the room explicitly chosen for that session.

## Requirements

### Functional Requirements

- **FR-001**: The system MUST show each room the learner has joined on the dashboard as a distinct room.
- **FR-002**: The system MUST show a room's name or other recognizable identity, vocabulary count, and room-specific sync state when that information is available.
- **FR-003**: The system MUST let the learner request synchronization for one explicitly selected room.
- **FR-004**: A room sync MUST retrieve and update vocabulary only for the selected room; it MUST NOT synchronize all rooms as a side effect.
- **FR-005**: The dashboard MUST NOT offer a single action to synchronize every room.
- **FR-006**: The system MUST keep vocabulary, removal state, and sync outcome separate for each room, including when identical words occur in multiple rooms.
- **FR-007**: The system MUST let the learner open vocabulary review and start practice in the context of a selected room.
- **FR-008**: Vocabulary review and practice for a selected room MUST include only vocabulary associated with that room.
- **FR-009**: The system MUST report room-specific success, empty, and failure outcomes and preserve that room's last successfully imported vocabulary after a failed sync.
- **FR-010**: The system MUST distinguish a learner with no joined rooms from a temporary failure to retrieve room membership.
- **FR-011**: The system MUST prevent repeated synchronization of the same room from creating duplicate vocabulary within that room.
- **FR-012**: The system MUST retain historical practice results when room membership or room vocabulary changes.

### Key Entities

- **Hypothesis Room**: A room the learner has joined, with its recognizable identity and its own vocabulary and synchronization state.
- **Room Vocabulary Entry**: A word or phrase sourced from a room and managed independently of entries in other rooms.
- **Room Sync Result**: The outcome and time of the learner's most recent synchronization request for one room.
- **Practice Session**: A set of attempts associated with the room whose vocabulary the learner chose to practice.

## Success Criteria

### Measurable Outcomes

- **SC-001**: Learners can identify every room they have joined and its current vocabulary count from the dashboard in under 10 seconds.
- **SC-002**: At least 95% of learners can sync a chosen room without assistance on their first attempt.
- **SC-003**: In all acceptance tests, syncing one room changes vocabulary and sync status only for that room; no test results in an all-room sync.
- **SC-004**: At least 95% of valid vocabulary entries from a successfully synced room are available in that room's vocabulary view within 30 seconds.
- **SC-005**: In usability testing, at least 90% of learners correctly understand which room supplies the words in a room-scoped practice session.
- **SC-006**: Repeated syncs create no duplicate entries within a room, while words present in multiple rooms remain independently available in each.

## Assumptions

- “Room” refers to a Hypothesis group the learner has joined.
- The learner's Hypothesis account is already connected and authorized; this feature does not add account setup or room membership management.
- The existing vocabulary eligibility rules continue to apply within each room.
- The learner starts vocabulary review and practice from a chosen room, and the selected room remains the scope for those actions until the learner chooses another room.
- If a learner leaves a room, its historical practice results are retained; previously imported entries are not reassigned to another room.

## Out of Scope

- Joining, leaving, creating, or renaming Hypothesis rooms from TypingNeko.
- Synchronizing all rooms in a single action or on an automatic schedule.
- Combining words from multiple rooms into one practice session.
- Changing the existing rules for which Hypothesis annotations qualify as vocabulary.