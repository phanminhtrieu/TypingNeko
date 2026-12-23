# Feature Specification: Typing Annotation Comments

**Feature Branch**: `014-typing-annotation-comments`

**Created**: 2026-12-22

**Status**: Draft

**Input**: User description: "I want a box that show the comment that user commented about that highlighted text. That box display when user complete the word. Make it float, not broke the layout."

## Clarifications

### Session 2026-12-22

- Q: When should the annotation comment appear relative to the existing completed-word context controls? → A: Immediately on successful completion, before Space or Enter.
- Q: Which Hypothesis comment content should be shown? → A: Only the comment written on the annotation itself, not replies.

## User Scenarios & Testing

### User Story 1 - Read a Comment After Completing a Word (Priority: P1)

As a learner practicing an annotated word, I want to see the comment I wrote about its highlighted text as soon as I complete the word, so that I can recall why the text mattered while practicing.

**Why this priority**: Showing the learner's own note at the moment of recall provides the feature's primary learning value.

**Independent Test**: Practice a word linked to a Hypothesis annotation with a non-empty comment, complete it correctly, and verify that the comment appears before continuing to the next item.

**Acceptance Scenarios**:

1. **Given** the current practice item has a linked annotation with a non-empty comment, **When** the learner correctly completes the item, **Then** a floating comment box displays that comment immediately, before the learner presses Space or Enter.
2. **Given** the comment box is displayed, **When** the learner continues using the existing practice controls, **Then** the practice advances normally and the comment box is dismissed for the completed item.
3. **Given** the learner has not correctly completed the current item, **When** they type or make an incorrect attempt, **Then** no comment box is shown and the existing typing feedback remains unchanged.
4. **Given** the comment box is displayed, **When** the learner views it at desktop, tablet, or mobile sizes, **Then** the comment remains readable, the practice prompt and progress indicators retain their positions, and continuation controls remain accessible.
5. **Given** the learner retries a previously completed item, **When** they correctly complete the retry, **Then** that item's linked comments are shown again during its completed-item pause.
6. **Given** a completed item has a comment box displayed, **When** the learner continues using the existing keyboard controls, **Then** the comment is dismissed and the established accuracy, completion, and session-progress behavior is unchanged.

### User Story 2 - Review Comments from Multiple Annotations (Priority: P2)

As a learner, I want to see the distinct comments attached to the same practiced word when it has multiple linked annotations, so that I can review the notes from each occurrence.

**Why this priority**: A word may be sourced from several annotations, and omitting associated notes would make review incomplete.

**Independent Test**: Practice a word linked to multiple annotations with different non-empty comments, complete it, and verify that all distinct comments are available in the floating presentation without repeating identical comments.

**Acceptance Scenarios**:

1. **Given** a practice item has multiple linked annotations with distinct non-empty comments, **When** the item is correctly completed, **Then** each distinct comment is shown in a separate, readable part of the floating presentation.
2. **Given** multiple linked annotations contain the same comment, **When** the item is correctly completed, **Then** the repeated comment is not shown more than once.
3. **Given** a practice item has exactly one linked non-empty comment, **When** it is correctly completed, **Then** that comment is displayed once.

### User Story 3 - Continue When No Comment Exists (Priority: P2)

As a learner, I want practice to continue normally when an annotation has no comment, so that missing notes do not interrupt my session.

**Why this priority**: Comments are optional annotation content; their absence must not block vocabulary practice.

**Independent Test**: Complete an item whose linked annotations have no comment or only blank comments, and verify that no empty comment box appears and the existing continuation behavior still works.

**Acceptance Scenarios**:

1. **Given** the current item has no linked non-empty comment, **When** the learner correctly completes it, **Then** no empty comment box is displayed.
2. **Given** no comment box is displayed, **When** the learner continues, **Then** the existing practice flow advances without an extra step or error.

### Edge Cases

- The annotation comment is empty or contains only whitespace: it is treated as absent and does not produce an empty box.
- The current vocabulary item is linked to several annotations, some with comments and some without: only non-empty comments are presented.
- Several linked annotations have identical comment text: the same comment is presented once.
- A comment is unusually long or there are many comments: the content remains readable and the floating presentation remains within the available practice viewport without moving the practice layout or hiding continuation controls.
- A comment contains line breaks, punctuation, or non-Latin characters: its readable content is preserved.
- The learner retries a previously completed word: the comments associated with that item appear again only after successful completion of the retry.
- The learner restarts the session or moves to another item: a comment from a prior item is not left visible as though it belongs to the new item.

## Requirements

### Functional Requirements

- **FR-001**: After a learner correctly completes a practice item, the system MUST display the non-empty comment written on the Hypothesis annotation or annotations linked to that item; it MUST NOT display replies to those annotations.
- **FR-002**: The comment presentation MUST appear immediately after successful completion, before the learner presses Space or Enter to reveal context or continue.
- **FR-003**: The comment presentation MUST float over the practice experience without taking up normal layout space, shifting the practice prompt or progress indicators, or changing their dimensions.
- **FR-004**: The floating presentation MUST keep its content readable and MUST NOT prevent access to the practice continuation controls at supported viewport sizes.
- **FR-005**: When multiple linked annotations have distinct non-empty comments, the system MUST make each distinct comment available in the presentation; identical comments MUST NOT be repeated.
- **FR-006**: The system MUST treat missing, empty, or whitespace-only comments as absent and MUST NOT display an empty comment box when no usable comment exists.
- **FR-007**: The system MUST show no comment before successful completion of the current practice item.
- **FR-008**: Dismissing the completed-item state by continuing MUST dismiss its comment presentation and preserve the existing practice progression behavior.
- **FR-009**: Showing or dismissing comments MUST NOT change typing accuracy, completion status, session progress, or existing keyboard interactions.
- **FR-010**: When a completed item is retried, its associated comments MUST be shown again only after that retry is correctly completed.

### Key Entities

- **Practice Item**: A vocabulary word or phrase currently being typed and associated with one or more source annotations.
- **Annotation Comment**: Text written by the learner on a Hypothesis annotation associated with a highlighted passage.
- **Floating Comment Presentation**: A transient display of the distinct, non-empty annotation comments associated with a completed practice item.

## Success Criteria

### Measurable Outcomes

- **SC-001**: In acceptance testing, 100% of successfully completed practice items with non-empty linked comments display the associated comments before the learner continues.
- **SC-002**: In acceptance testing, items without non-empty comments display no empty comment box and remain continuable in 100% of tested cases.
- **SC-003**: In usability testing, at least 90% of learners can read the displayed comment and continue practice without assistance on their first attempt.
- **SC-004**: Across representative desktop, tablet, and mobile viewport sizes, displaying comments causes no displacement of the practice prompt or progress indicators and does not block continuation controls.
- **SC-005**: In acceptance testing, all distinct comments associated with a completed item are presented once, and no comments from a previous item remain visible after progression.

## Assumptions

- "Comment" means the learner-authored comment body written directly on the Hypothesis annotation associated with the practiced highlighted text; replies to the annotation and the source-page sentence excerpt are not comments for this feature.
- If one practice item is linked to multiple annotations, all distinct non-empty comments for those annotations are shown; repeated comments are shown once.
- Comments appear immediately on successful completion, before the existing Space or Enter context/continuation controls are used; they do not introduce a separate reveal or confirmation step.
- Existing continuation controls and their behavior remain unchanged.
- The floating presentation is transient and is not saved as practice history.

## Out of Scope

- Creating, editing, or deleting Hypothesis comments from the typing experience.
- Changing how vocabulary is imported, matched, grouped, or selected for practice.
- Changing source-context excerpts or adding new practice progression controls.
- Persisting comment presentations or adding comment-based scoring.
