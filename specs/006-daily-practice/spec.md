# Feature Specification: Daily Practice Mode

**Feature Branch**: `006-daily-practice`

**Created**: 2026-12-20

**Status**: Draft

**Input**: User description: "We already have rooms mode. Now I want to add Daily (or something) mode. In this mode, we can practice day by day. Each section just on 1 day. We have a list of the day on the week and we can choose 1 for start practicing (next day and after are disable). We also have a selection day filter, arrow for move to next or last week. You can see my image for design review."

## Clarifications

### Session 2026-12-20

- Q: What annotations make up a day's practice section? → A: Include all eligible annotations created on that exact date, with no 25-word cap.

## User Scenarios & Testing

### User Story 1 - Practice an Available Day (Priority: P1)

As a learner, I want to choose an available day and practice its section so that I can follow a steady day-by-day learning routine.

**Why this priority**: Starting a day's practice is the central value of Daily mode.

**Independent Test**: Open Daily mode, choose today or a past day with a section, start practice, and verify that the chosen day's section is the one practiced.

**Acceptance Scenarios**:

1. **Given** a learner opens Daily mode, **When** the weekly day selector is shown, **Then** each day is represented by a selectable day control and the selected date is visually distinct.
2. **Given** the learner selects an available day, **When** the learner starts practice, **Then** practice begins with all eligible annotations from the selected room whose Hypothesis creation date is that exact day, without a word-count cap.
3. **Given** no eligible annotations were created on the selected date, **When** the learner views or starts that day, **Then** the experience explains that no section is available and does not start an empty session, even if the room has words from other dates.
4. **Given** the learner completes or leaves a day's practice, **When** the learner returns to Daily mode, **Then** the selected date and its completion state are represented consistently.
5. **Given** an eligible annotation has no known Hypothesis creation timestamp, **When** the learner views the affected date, **Then** the annotation is not assigned using an update/import timestamp and the learner is told to sync for source date metadata.

### User Story 2 - Browse Weeks and Filter by Day (Priority: P2)

As a learner, I want to browse weeks and select a day so that I can review the daily schedule for another week without losing my place.

**Why this priority**: Week navigation lets learners review completed days and understand upcoming availability while keeping the daily schedule focused.

**Independent Test**: Use the previous-week and next-week controls, verify that the displayed week changes, select a date, and verify the schedule reflects that date.

**Acceptance Scenarios**:

1. **Given** a week is displayed, **When** the learner activates the previous-week or next-week arrow once or repeatedly, **Then** each activation immediately updates the displayed week by exactly seven calendar days, updates the date controls, and leaves the learner able to activate either arrow again.
2. **Given** a learner selects a day in the displayed week, **When** the day selection is applied, **Then** the selected day is reflected in the schedule and its assigned section is shown when available.
3. **Given** the learner browses another week and returns to the current week, **When** the week selector is shown again, **Then** today is identifiable and the current week's date choices remain accurate.

### User Story 3 - Understand Locked Future Days (Priority: P1)

As a learner, I want future days to be visibly unavailable so that I know which daily sections I can start now and which will unlock later.

**Why this priority**: The future-day restriction is an essential rule of the requested day-by-day progression.

**Independent Test**: In the current week, verify that today and earlier dates can be selected while later dates cannot be selected or started.

**Acceptance Scenarios**:

1. **Given** the current week is displayed, **When** the learner views days after today, **Then** those future days are visibly disabled and cannot be selected or started.
2. **Given** a future date is displayed in a later week, **When** the learner attempts to select or start that date, **Then** the date remains unavailable.
3. **Given** the calendar date advances to a previously locked day, **When** the learner opens Daily mode, **Then** that date becomes available without requiring an unrelated action.

### Edge Cases

- The week crosses a month or year boundary: week navigation still advances or retreats by seven calendar days and shows the correct dates.
- The learner's local date changes while Daily mode is open: availability is recalculated against the current local date when the schedule is refreshed or revisited.
- The learner browses a future week: its future dates remain disabled; browsing does not grant early access.
- The learner browses a past week: its dates can be reviewed and sections can be practiced again if available.
- A date has already been completed: it remains available for review or another practice attempt, and its completion state remains visible.
- No eligible annotations were created on a date: that date has no section; annotations created on other dates are not borrowed to fill it.
- More than 25 eligible annotations were created on a date: all of them belong to that date's section and are available for practice; none are silently truncated.
- An existing annotation has no locally stored Hypothesis creation timestamp: do not infer its creation date from its update or import time; ask the learner to sync so the source timestamp can be refreshed, and do not assign it to a day until known.
- A date's section is missing or unavailable: the learner receives a clear unavailable/empty state and cannot begin an empty practice session.
- The learner changes the selected room or vocabulary source: Daily mode uses the currently selected source and does not mix content from other sources.
- The week contains a daylight-saving-time transition: each displayed day remains a unique local calendar date and is not skipped or duplicated.

## Requirements

### Functional Requirements

- **FR-001**: The practice experience MUST provide Daily mode as a distinct choice alongside the existing room-based practice mode.
- **FR-002**: Daily mode MUST present a seven-day week selector with a clearly identifiable selected date and current date.
- **FR-003**: The learner MUST be able to move the displayed week backward or forward by exactly one week using previous-week and next-week controls; each activation MUST update the displayed dates immediately and MUST leave both controls usable for subsequent activations.
- **FR-004**: The learner MUST be able to select any date that is today or earlier, including dates in previously displayed weeks.
- **FR-005**: Dates later than the learner's current local calendar date MUST appear disabled and MUST NOT be selectable or startable.
- **FR-006**: Each calendar date MUST correspond to one section containing each otherwise eligible annotation from the selected room whose Hypothesis creation calendar date, interpreted in the learner's local time zone, exactly matches that date; distinct annotations MUST remain distinct even when their highlighted text is identical, annotations from other dates MUST NOT be included, and the section MUST NOT have a 25-word cap.
- **FR-007**: The learner MUST be able to start practice for the selected available date when that date has an available section.
- **FR-008**: The experience MUST prevent starting a session for a date with no available section and MUST explain why practice cannot start.
- **FR-009**: The selected date's section and completion state MUST be represented consistently when the learner changes weeks and returns to that date.
- **FR-010**: The system MUST make a previously locked date available when it becomes today, without requiring the learner to change a setting.
- **FR-011**: Completing a date's section MUST NOT make later dates available before their calendar dates.
- **FR-012**: The daily schedule MUST follow the learner's local calendar date and remain correct across month, year, and daylight-saving-time boundaries.
- **FR-013**: Daily mode MUST use the learner's currently selected room or vocabulary source and MUST NOT combine content from other sources.
- **FR-014**: A completed date MUST remain available for review or repeat practice without erasing its recorded completion state.
- **FR-015**: If an annotation's Hypothesis creation timestamp is unknown, the system MUST NOT infer its date from an update or import timestamp and MUST explain that a sync is needed before it can be assigned to a day.

### Key Entities

- **Daily Practice Date**: A local calendar date shown in the weekly selector, with its availability and completion state.
- **Daily Practice Section**: The single section assigned to a date and presented when that date's practice is started.
- **Practice Session**: An attempt to complete the section assigned to a selected date, using the learner's currently selected content source.
- **Week Selection**: The seven consecutive calendar dates currently displayed, with one optional selected date.

## Success Criteria

### Measurable Outcomes

- **SC-001**: At least 90% of learners can identify today's date, the selected date, and unavailable future dates within five seconds of viewing the weekly selector.
- **SC-002**: At least 90% of first-time learners can select an available day and begin its section without assistance within one minute.
- **SC-003**: In all acceptance tests, no future date can be selected or started, including dates displayed in later weeks.
- **SC-004**: In all acceptance tests, starting practice for a date uses only that date's section and the currently selected content source.
- **SC-005**: Previous/next week navigation always changes the displayed seven-day range by exactly seven calendar days, including across month and year boundaries.
- **SC-006**: At least 90% of learners correctly understand how to browse to another week and return to the current week during usability testing.
- **SC-007**: For any selected date, the section includes every eligible annotation created in the selected room on that exact local calendar date, excludes annotations created on other dates, and does not truncate sections larger than 25 words.
- **SC-008**: An annotation with no known Hypothesis creation timestamp is never assigned using its update/import time, and the learner is told how to refresh the missing source metadata.

## Assumptions

- The existing room-based practice flow remains available and is not replaced by Daily mode.
- A day's section is the snapshot of all otherwise eligible annotations in the selected room created on that exact date according to Hypothesis creation timestamps interpreted in the learner's local time zone. There is no 25-word cap; annotations from other dates are not borrowed into an empty or shorter day.
- Existing annotations without a known source creation timestamp are not assigned to a day until a sync provides that value; update and first-import timestamps are not substitutes.
- Dates are evaluated using the learner's local calendar date; weeks begin on Monday to match the seven-day layout in the design reference.
- Today and all past dates are selectable. Past dates may be practiced again; future dates remain locked even when viewed by navigating forward.
- Daily mode uses the learner's currently selected room or vocabulary source. Changing sources does not combine their sections.
- The attached sketch is a design reference for the weekly selector, selected-day emphasis, disabled future days, week navigation arrows, and a start action; visual styling and exact labels may be refined during planning.

## Out of Scope

- Replacing or changing the existing room-based practice mode.
- Allowing learners to unlock or start future dates early.
- Changing the existing rules that determine which Hypothesis annotations qualify as vocabulary.
- Adding recurring reminders, notifications, streak rewards, or calendar integrations.
- Combining vocabulary from multiple rooms or other sources into one daily section.