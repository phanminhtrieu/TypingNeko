# Feature Specification: Start Daily Practice

**Feature Branch**: `008-start-daily-practice`

**Created**: 2026-12-21

**Status**: Draft

**Input**: User description: "Replace the current black box with the centered start-no-background.svg artwork; clicking it opens the daily practice screen, where the learner can choose a room."

## Clarifications

### Session 2026-12-21

- Q: After the learner chooses a room, what happens when that room has a section for today? → A: Start today's practice immediately; if today's section is unavailable, open the room's schedule.

## User Scenarios & Testing

### User Story 1 - Open Daily Practice (Priority: P1)

As a learner on the home screen, I want a clear, centered start image that opens Daily Practice when activated, so I can quickly reach the daily learning flow.

**Why this priority**: This is the primary entry point requested and makes Daily Practice discoverable from the home screen.

**Independent Test**: From the home screen, activate the centered start image and verify that the Daily Practice room-selection screen opens.

**Acceptance Scenarios**:

1. **Given** a learner is on the home screen, **When** the screen is displayed, **Then** the old dark hero box and its decorative lettering are replaced by the supplied start artwork centered in the main content area.
2. **Given** the home screen is displayed, **When** the learner activates the start artwork, **Then** the Daily Practice room-selection screen is shown.
3. **Given** the learner uses a keyboard or assistive technology, **When** they navigate to and activate the start control, **Then** it is identifiable as the action to begin daily practice and opens the same destination.

### User Story 2 - Choose a Room for Daily Practice (Priority: P1)

As a learner starting Daily Practice, I want to choose which available room to study, so the daily schedule and vocabulary belong to the room I intend to practice.

**Why this priority**: Room selection is the necessary next step after entering Daily Practice and ensures practice is scoped to the learner's chosen content.

**Independent Test**: Open the Daily Practice room-selection screen and choose a room with a section for today; verify that today's practice starts immediately and uses only that room. Choose a room without a section for today and verify that its schedule opens with today selected.

**Acceptance Scenarios**:

1. **Given** the learner opens Daily Practice and has multiple available rooms, **When** the room-selection screen appears, **Then** each available room is presented as an identifiable choice.
2. **Given** the room-selection screen is displayed and the chosen room has a section for today, **When** the learner chooses that room, **Then** today's practice starts immediately for that room without an extra start action.
3. **Given** the learner has no available rooms, **When** the room-selection screen appears, **Then** the learner is shown a clear empty state and is not sent to a room-specific schedule.
4. **Given** the learner chooses a room with no section available today, **When** the room choice is applied, **Then** that room's schedule opens with today selected so the learner can choose another available date.
5. **Given** the learner starts today's practice or views the selected room's schedule, **When** room-scoped content is shown, **Then** its vocabulary and progress are not combined with those of another room.

### Edge Cases

- The start artwork is activated repeatedly: the learner reaches the Daily Practice room-selection screen without duplicate or confusing navigation.
- The home screen is viewed at narrow and wide viewport sizes: the artwork remains centered and the action remains usable.
- A learner has no rooms available: they receive a clear explanation instead of a blank or unusable selection screen.
- A learner has only one available room: it remains clearly selectable and opens its own Daily Practice schedule.
- The artwork cannot be displayed: the entry action remains understandable and usable through an accessible text alternative or equivalent control label.

## Requirements

### Functional Requirements

- **FR-001**: The home screen MUST replace the existing dark hero box and decorative lettering with the supplied start artwork as the primary Daily Practice entry point.
- **FR-002**: The start artwork MUST be centered in the main content area and remain visually centered at supported screen sizes.
- **FR-003**: The start artwork MUST provide a clearly understandable, operable action that opens the Daily Practice room-selection screen.
- **FR-004**: The start action MUST be usable by pointer, keyboard, and assistive technology, with an accessible name that communicates its purpose.
- **FR-005**: The Daily Practice entry screen MUST present each available room as a distinct choice when one or more rooms are available.
- **FR-006**: Choosing a room MUST open Daily Practice for that room and keep its vocabulary and progress separate from other rooms.
- **FR-007**: When no rooms are available, the room-selection screen MUST explain that there are no rooms to choose and MUST NOT open a room-specific schedule.
- **FR-008**: Repeated activation of the home-screen entry MUST not create duplicate or ambiguous navigation outcomes.
- **FR-009**: Existing room-based practice entry points and the Daily Practice schedule behavior MUST remain available and unchanged by this entry-screen update.
- **FR-010**: After a learner chooses a room from the Daily Practice room-selection screen, the system MUST immediately start that room's practice for today when today's section is available; when today's section is unavailable, it MUST open that room's schedule with today selected.

### Key Entities

- **Practice Room**: A learner's available vocabulary source, selected before entering a room-specific daily schedule.
- **Daily Practice Entry**: The home-screen action that takes the learner to the Daily Practice room choices.

## Success Criteria

### Measurable Outcomes

- **SC-001**: In usability testing, at least 90% of learners can identify and activate the Daily Practice entry within 10 seconds of viewing the home screen.
- **SC-002**: In acceptance testing, 100% of activations of the start artwork lead to the Daily Practice room-selection screen.
- **SC-003**: In acceptance testing, selecting a room immediately starts today's practice when a section is available; otherwise it opens that room's schedule with today selected, and no content from another room is included.
- **SC-004**: In acceptance testing, a learner with no available rooms sees a clear empty state and cannot enter a room-specific schedule.
- **SC-005**: In accessibility checks, the start action can be discovered and activated with keyboard navigation and is announced with a purpose-revealing name.
- **SC-006**: In layout checks at narrow and wide supported screen sizes, the start artwork remains centered and its action remains usable.

## Assumptions

- The supplied start artwork is the intended replacement for the existing home-screen hero panel and decorative lettering.
- Daily Practice already has a room-selection step followed by a room-specific schedule; this feature makes that flow the destination of the home-screen entry.
- The existing room list is the authoritative set of choices; this feature does not add, remove, or synchronize rooms.
- Choosing a room starts today's practice immediately when that room has a section today; if not, the learner is taken to that room's schedule to choose another date.
- Existing room-based practice and all daily scheduling, vocabulary eligibility, and progress rules remain unchanged.

## Out of Scope

- Changing how rooms are created, joined, refreshed, or synchronized.
- Changing the daily schedule, date availability, vocabulary eligibility, practice sessions, or progress rules.
- Replacing the existing room-based practice flow.
- Adding new room-management features or combining vocabulary from multiple rooms.
