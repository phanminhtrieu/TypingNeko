# Feature Specification: Add Vocabulary Tag

**Feature Branch**: `010-add-vocabulary-tag`

**Created**: 2026-12-21

**Status**: Draft

**Input**: User description: "I cannot add more tag"

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Add a Vocabulary Tag (Priority: P1)

As a learner managing my practice filter, I want to enter a new vocabulary tag and add it successfully so that my subsequent room syncs include annotations matching that tag.

**Why this priority**: Adding tags is a core tag-management action, and the current experience prevents the learner from extending the configured filter.

**Independent Test**: Open Settings, enter a previously unused tag name, submit the tag, and verify that the tag appears in the vocabulary-tag list and remains present after reloading Settings.

**Acceptance Scenarios**:

1. **Given** the learner is signed in and opens Settings, **When** they type a non-empty, unused tag name into the add-tag field, **Then** the add action becomes available and the learner can submit it.
2. **Given** the learner submits a valid unused tag name, **When** the add action completes successfully, **Then** the tag is shown in the configured tag list and the add-tag field is cleared.
3. **Given** the learner reloads Settings after successfully adding a tag, **When** the tag settings load, **Then** the newly added tag is still shown.

---

### User Story 2 - Submit the Tag from the Keyboard (Priority: P2)

As a learner, I want to add a tag using the same keyboard interaction as the rest of the form so that I do not have to discover pointer-specific behavior.

**Why this priority**: Keyboard submission is part of the normal form interaction and should not depend on moving focus away from the field before an add action is available.

**Independent Test**: Enter a valid tag name and press Enter while the add-tag field is focused, then verify the tag is added and the field is cleared.

**Acceptance Scenarios**:

1. **Given** a valid tag name is in the add-tag field, **When** the learner presses Enter in that field, **Then** the tag is submitted once and appears in the list.
2. **Given** an add request is in progress, **When** the learner repeats a submit action, **Then** only one tag is created and the learner receives clear progress or completion feedback.

---

### User Story 3 - Keep Validation Clear (Priority: P3)

As a learner, I want invalid tag names to be identified without changing my existing tags so that I can correct the name and try again.

**Why this priority**: A reliable add action must not silently fail or create ambiguous configuration when a name is blank, duplicate, or too long.

**Independent Test**: Attempt to add blank, duplicate, and over-length tag names, then verify that each attempt is rejected and the existing tag list is unchanged.

**Acceptance Scenarios**:

1. **Given** the add-tag field is blank or contains only whitespace, **When** the learner views or submits the form, **Then** the add action is unavailable or a clear required-name message is shown and no tag is added.
2. **Given** the learner enters a tag that duplicates an existing configured tag without regard to case or surrounding whitespace, **When** they submit it, **Then** a clear duplicate-name message is shown and the list is unchanged.
3. **Given** the learner enters a tag longer than 100 characters, **When** they submit it, **Then** a clear length message is shown and the list is unchanged.

---

### Edge Cases

- The learner types a tag name while focus remains in the add-tag field: the add action reflects the current field value without requiring an additional field interaction.
- The learner submits a valid tag quickly, then submits again: duplicate or repeated requests do not add the same tag twice or create duplicate entries.
- The learner enters surrounding whitespace around a valid tag: the stored tag name is trimmed and only the trimmed name is shown.
- A tag is added while another tag operation is in progress: conflicting actions are prevented or safely serialized so one operation does not overwrite another.
- The learner temporarily loses connection or the request fails: existing tags remain unchanged and the learner receives a visible error.
- The learner enters text, then edits or deletes it: editing or deleting existing tags remains available and is not blocked by the add form.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The system MUST update the availability of the add-tag action as the learner types, without requiring the field to lose focus first.
- **FR-002**: The system MUST allow the learner to add a valid, unused tag name from the add-tag form.
- **FR-003**: The system MUST submit the add-tag form when the learner presses Enter while the add-tag field is focused.
- **FR-004**: The system MUST clear the add-tag field after a successful add operation.
- **FR-005**: The system MUST display a newly added tag in the configured vocabulary-tag list immediately after a successful operation.
- **FR-006**: The system MUST prevent repeated submission while an add operation is in progress and process at most one add operation for one submit action.
- **FR-007**: The system MUST reject blank tag names, duplicate names after trimming and case normalization, and names longer than 100 characters.
- **FR-008**: The system MUST preserve the existing configured tag list when an add operation fails validation or cannot complete.
- **FR-009**: The system MUST show a clear success or failure message for an add attempt.
- **FR-010**: The system MUST keep each learner's configured tags private and persist additions in that learner's workspace.
- **FR-011**: The system MUST use an added tag for subsequent room synchronization; the addition must not edit existing Hypothesis annotations.

### Key Entities *(include if feature involves data)*

- **Learner Workspace**: The private area whose vocabulary-tag configuration belongs to the signed-in learner.
- **Vocabulary Tag**: A trimmed, unique, case-insensitively matched tag name used to qualify Hypothesis annotations during later room syncs.
- **Tag Add Operation**: A learner-initiated request to append a valid tag to the learner's current vocabulary-tag configuration.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: In usability testing, at least 95% of learners can add a valid new tag from Settings on their first attempt without assistance.
- **SC-002**: The add action becomes available within the normal rendered interaction as soon as a non-empty, non-whitespace tag is present, with no loss of typed characters.
- **SC-003**: Keyboard submission adds exactly one tag for Enter submissions and does not require a separate pointer action.
- **SC-004**: In all acceptance tests, blank, duplicate, and over-length attempts leave the existing tag list unchanged and produce a visible validation message.
- **SC-005**: A successful tag addition remains visible after Settings is reloaded and is used by the next successful room sync.
- **SC-006**: Repeated activation during one pending add request creates no duplicate tag entry.

## Assumptions

- The existing Settings screen and tag-management capability remain the entry point for this feature.
- The learner is already signed in and owns the workspace used to load and update tags.
- Existing tag rules remain in effect: names are trimmed, limited to 100 characters, and unique without regard to case.
- A tag addition changes future synchronization behavior; it does not modify tags already stored on Hypothesis annotations.
- Existing room synchronization behavior and tag matching rules are unchanged.

## Out of Scope

- Creating, editing, or deleting tags directly on Hypothesis annotations.
- Changing the maximum tag length or case-normalization rules.
- Adding tags outside the Settings screen.
- Changing synchronization of already imported vocabulary or historical practice results.
