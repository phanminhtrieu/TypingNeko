# Feature Specification: Daily Practice Tag Filter

**Feature Branch**: `011-daily-practice-tag-filter`

**Created**: 2026-12-21

**Status**: Draft

**Input**: User description: "After choosing a room for Daily Practice, show a popup with all added tags so I can choose or unchoose tags, or choose all tags."

## Clarifications

### Session 2026-12-21

- Q: How should daily sections and progress behave for different confirmed tag selections on the same room and date? → A: Each distinct tag selection has its own date sections and progress.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Choose Tags Before Daily Practice (Priority: P1)

As a learner who has selected a Daily Practice room, I want to choose which of my configured vocabulary tags to practice so that the session contains words relevant to my current goal.

**Why this priority**: Tag selection is the primary requested change and must happen before the learner enters room-specific Daily Practice.

**Independent Test**: Select a room, verify the tag chooser lists the learner's configured tags, deselect one, confirm the choice, and verify that the resulting practice contains only eligible words associated with the selected tags and keeps progress separate from another tag selection.

**Acceptance Scenarios**:

1. **Given** a learner selects a room and has configured vocabulary tags, **When** the room selection is applied, **Then** a popup lists all of that learner's configured tags and each tag's selection state is clear.
2. **Given** the tag chooser is open, **When** the learner deselects or reselects an individual tag, **Then** only that tag's state changes and the updated selection is reflected in the pending practice choice.
3. **Given** the learner has changed one or more tag choices, **When** they confirm the selection, **Then** Daily Practice continues for the selected room using words associated with at least one selected tag.
4. **Given** the room has a section available today, **When** the learner confirms the tag selection, **Then** today's practice starts for that room with the selected tag filter.
5. **Given** the room has no section available today for the selected tags, **When** the learner confirms the tag selection, **Then** that room's schedule opens and the selected tags continue to determine which dates have practice sections.
6. **Given** the learner has practiced the same room and date with one selected tag set, **When** they later return with that same set or a different set, **Then** the same set resumes its own section and progress while the different set uses separate section and progress.

### User Story 2 - Select All Tags (Priority: P1)

As a learner, I want a single action to select all configured tags so that I can quickly return to the broadest available Daily Practice selection.

**Why this priority**: The user explicitly requested a select-all action, and it provides a fast way to include all configured vocabulary tags.

**Independent Test**: Deselect multiple tags, activate the select-all action, and verify every listed tag is selected before confirming.

**Acceptance Scenarios**:

1. **Given** one or more configured tags are unselected, **When** the learner activates “Select all,” **Then** every listed tag becomes selected.
2. **Given** every listed tag is already selected, **When** the learner activates “Select all,” **Then** the selection remains unchanged and all tags remain selected.
3. **Given** the learner confirms with all tags selected, **When** Daily Practice begins or the schedule opens, **Then** all eligible vocabulary from that room is included, matching the existing unfiltered behavior.

### User Story 3 - Cancel or Recover from an Empty Selection (Priority: P2)

As a learner, I want to cancel tag selection or understand when I have selected no tags so that I do not accidentally start practice with an unintended filter.

**Why this priority**: Clear cancellation and empty-selection behavior prevent a confusing or unusable transition after room selection.

**Independent Test**: Open the tag chooser, cancel and verify room selection remains available; reopen, deselect all tags, and verify the learner cannot confirm an empty selection.

**Acceptance Scenarios**:

1. **Given** the tag chooser is open, **When** the learner cancels it, **Then** no tag-filtered practice starts and the learner returns to the room choices.
2. **Given** the tag chooser is open and all tags are unselected, **When** the learner views the confirmation action, **Then** confirmation is unavailable and the learner is told to select at least one tag or choose all tags.
3. **Given** the learner has configured no vocabulary tags, **When** they select a room, **Then** they can continue using the existing Daily Practice behavior without being blocked by an empty tag chooser.

### Edge Cases

- A learner has only one configured tag: it is listed and can be selected or unselected; an empty selection cannot be confirmed.
- A learner's configured tag list changes while the chooser is open: the learner is not shown a false successful selection, and the next attempt reflects the current configured list.
- Selected tags match no eligible words in the room or on a date: the learner sees the existing clear no-practice-available state, and words from unselected tags are not substituted.
- The room has no section today for the chosen tags: the schedule opens for that room and applies the same tag selection when evaluating dates.
- The learner cancels or reopens the chooser: canceled choices are not treated as confirmed selections.
- The learner uses only a keyboard or assistive technology: tags, Select all, cancel, and confirmation remain identifiable and operable.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: After a learner selects a Daily Practice room that has configured vocabulary tags, the system MUST show a popup listing every tag configured by that learner.
- **FR-002**: The popup MUST make each tag's selected or unselected state clear and MUST let the learner change each tag independently.
- **FR-003**: The popup MUST provide a “Select all” action that selects every listed tag.
- **FR-004**: The system MUST initially select all configured tags so that confirming without changes preserves the existing all-vocabulary Daily Practice behavior.
- **FR-005**: The system MUST require at least one selected tag before the learner can confirm a selection.
- **FR-006**: When the learner confirms, Daily Practice MUST include only eligible words in the selected room that are associated with at least one selected tag; words associated only with unselected tags MUST be excluded.
- **FR-007**: The confirmed tag selection MUST be applied when determining whether today's section or another date's section is available, and MUST remain in effect while the learner browses that room's schedule during the same entry flow.
- **FR-008**: After confirmation, the system MUST preserve the existing room-selection destination behavior: start today's practice when a section is available today; otherwise open that room's schedule with today selected.
- **FR-009**: Canceling the popup MUST return the learner to room choices without starting practice or applying the pending tag selection.
- **FR-010**: If the learner has no configured tags, the system MUST allow them to continue with the existing Daily Practice behavior without requiring a tag selection.
- **FR-011**: The tag chooser and all of its actions MUST be operable by keyboard and assistive technology.
- **FR-012**: The system MUST keep the learner's existing configured tags unchanged; selecting tags for Daily Practice MUST NOT add, edit, or remove tags.
- **FR-013**: If the selected tags match no eligible vocabulary, the system MUST show a clear unavailable/empty state and MUST NOT silently include words that do not match the selection.
- **FR-014**: Daily sections and progress MUST be distinct for each different selected tag set within the same room and date; returning with the same tag set MUST resume its existing section and progress without combining it with another tag set.

### Key Entities *(include if feature involves data)*

- **Practice Room**: The learner's selected source of vocabulary and daily sections.
- **Vocabulary Tag**: A tag configured by the learner and associated with eligible vocabulary in a room.
- **Daily Practice Tag Selection**: The set of configured tags selected for a room's current Daily Practice entry flow.
- **Daily Practice Section**: The room-, date-, and selected-tag-set-specific set of eligible words, with progress isolated from sections created for other selected tag sets.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: At least 90% of learners can select a room, identify the tag chooser's purpose, and confirm their desired tag set within 30 seconds without assistance.
- **SC-002**: In all acceptance tests, changing a tag affects only that tag, and Select all results in every configured tag being selected.
- **SC-003**: In all acceptance tests, practice includes only words associated with at least one selected tag and excludes words associated only with unselected tags.
- **SC-004**: In all acceptance tests, confirming all tags preserves the current all-vocabulary behavior, and an empty selection cannot be confirmed.
- **SC-005**: In all acceptance tests, confirming tags preserves existing room-specific routing to today's practice or the room schedule as appropriate.
- **SC-006**: At least 90% of learners can cancel the chooser or recover from an empty selection without losing their room-selection context.
- **SC-007**: Keyboard-only acceptance checks can select/unselect tags, select all, cancel, and confirm without pointer input.
- **SC-008**: In all acceptance tests, different selected tag sets for the same room and date have separate sections and progress, while returning with the same selection resumes its prior section and progress.

## Assumptions

- “Added tags” means the vocabulary tags already configured by the signed-in learner, not tags created or discovered by this popup.
- When multiple tags are selected, a word is included if it is associated with any selected tag.
- All configured tags are selected when the popup first opens, preserving the existing behavior unless the learner narrows the selection.
- A tag selection applies only to the current Daily Practice entry flow and its schedule browsing; it does not change the learner's configured tags or become a persistent selection preference for later entries. The resulting section and progress are retained separately for each distinct selected tag set.
- If no tags have been configured, the existing Daily Practice behavior remains available and no tag chooser is required.
- Existing room isolation, date availability, progress, and practice rules remain unchanged apart from applying the selected tag filter.

## Out of Scope

- Adding, editing, or deleting vocabulary tags.
- Changing which tags are configured for synchronization or which words are associated with tags.
- Persisting tag choices as a learner preference across separate Daily Practice entries.
- Changing room management, daily scheduling rules, or practice scoring.