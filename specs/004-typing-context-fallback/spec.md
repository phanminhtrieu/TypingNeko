# Feature Specification: Typing Context Fallback

**Feature Branch**: `004-typing-context-fallback`  
**Created**: 2026-12-19  
**Status**: Draft

## Clarifications

### Session 2026-12-19

- Q: Where should fallback sentences come from? → A: Extract the sentence around the highlighted word from the original source page.
- Q: What should Enter do after the word is correct? → A: Enter mirrors Space: first press reveals context; the next advances.

## User Scenarios & Testing

### User Story 1 - Reveal a Word in Context (Priority: P1)

As a learner practicing vocabulary, I want to see the completed word in a source sentence before moving on so that I can recall how the word is used in context.

**Why this priority**: Seeing the word in context is the main learning benefit of this feature, while preserving the existing typing feedback and progression.

**Independent Test**: Complete a vocabulary word correctly, press Space once, and verify that a fallback box displays a sentence containing the practiced word, with that word highlighted; press Space again and verify that the next practice word appears.

**Acceptance Scenarios**:

1. **Given** a learner has typed the current word correctly, **When** they press Space for the first time, **Then** the completed word remains visible and the available context fallback box or boxes are shown without advancing the practice item.
2. **Given** a fallback box is shown, **When** the learner views its sentence, **Then** the practiced word is visually distinguished within the sentence.
3. **Given** the fallback box is shown, **When** the learner presses Space a second time, **Then** the current practice item is completed and the next word is presented.
4. **Given** the learner has not completed the current word correctly, **When** they press Space, **Then** the system does not reveal context or advance to the next word and retains the existing typing feedback behavior.
5. **Given** a learner has typed the current word correctly, **When** they press Enter and then Space or Enter, **Then** the first key reveals context without advancing and the second key advances to the next word.

### User Story 2 - Review Multiple Contexts (Priority: P2)

As a learner, I want to see more than one fallback box when a practiced word has multiple available source contexts so that I can compare its usage across the material I selected.

**Why this priority**: A vocabulary word may be linked to multiple annotations or source occurrences, and showing the available contexts makes practice more useful without changing the core typing flow.

**Independent Test**: Practice a word with multiple distinct available source contexts, reveal the fallback, and verify that each context appears in its own box and includes the highlighted practiced word.

**Acceptance Scenarios**:

1. **Given** a practiced word has multiple distinct source contexts, **When** the learner reveals the fallback, **Then** each available context is displayed in a separate box.
2. **Given** a practiced word has one available source context, **When** the learner reveals the fallback, **Then** one box is displayed.
3. **Given** no usable source context is available, **When** the learner reveals the fallback, **Then** the practice flow remains usable, the learner is clearly told that context is unavailable, and a second Space still advances to the next word.

### User Story 3 - Open the Source Material (Priority: P2)

As a learner, I want to open the source for a fallback sentence by clicking its box so that I can read more of the original material.

**Why this priority**: The fallback is most useful when the learner can return to the original source for further reading.

**Independent Test**: Reveal a fallback box linked to a source, click it, and verify that the corresponding source opens.

**Acceptance Scenarios**:

1. **Given** a fallback box has an associated source, **When** the learner clicks the box, **Then** the associated source opens for review.
2. **Given** multiple fallback boxes are shown, **When** the learner clicks one box, **Then** the source associated with that specific box opens.
3. **Given** a fallback box has no usable source link, **When** the learner views or clicks it, **Then** the box does not imply that it can navigate to a source and practice remains unaffected.

## Edge Cases

- The learner presses Space before the word is correct: existing incorrect/incomplete typing feedback is retained; no fallback is shown and the practice item does not advance.
- The practiced text is a phrase containing spaces: spaces required to type the phrase remain part of the typing action; the reveal-and-advance sequence begins only after the full phrase is correctly completed.
- The same word appears more than once in one source context: the context is shown once, with a matching occurrence of the practiced text highlighted.
- Duplicate source contexts are available through multiple annotations: contexts whose sentences match after Unicode Form C normalization, outer whitespace trimming, internal whitespace collapse, and invariant case-insensitive comparison are shown only once; punctuation is preserved and remains significant.
- The source text uses different capitalization or punctuation around the practiced word: the matching occurrence is highlighted while the sentence's original readable text is preserved.
- Context is temporarily unavailable or a source cannot be opened: the learner receives a clear unavailable state, and can continue practice.
- The learner has several fallback boxes: each remains independently clickable and opens its own associated source.

## Requirements

### Functional Requirements

- **FR-001**: After a learner correctly completes the current practice item, the system MUST preserve the existing correct-completion visual feedback.
- **FR-002**: The system MUST show available fallback context when the learner presses Space once after correctly completing the current practice item.
- **FR-003**: The system MUST NOT advance to the next practice item when the first post-completion Space reveals fallback context.
- **FR-004**: For each usable source page associated with a vocabulary item, the system MUST provide the sentence around the annotation's highlighted word or phrase as fallback context when that sentence can be identified.
- **FR-005**: The system MUST visually distinguish the practiced word or phrase within each fallback sentence without obscuring the sentence text.
- **FR-006**: The system MUST display a separate fallback box for each distinct available source context, and MUST avoid showing duplicate contexts more than once for the same practice item.
- **FR-007**: When no usable context is available, the system MUST clearly indicate that context could not be shown and MUST allow the learner to continue.
- **FR-008**: After fallback context has been revealed, the system MUST advance to the next practice item when the learner presses Space again.
- **FR-009**: The system MUST NOT reveal fallback context or advance the practice item when Space is pressed before the current item is correctly completed.
- **FR-010**: Each fallback box with an associated source MUST be clickable and open the source associated with that context.
- **FR-011**: A fallback box without an associated source MUST NOT present itself as a working source-navigation control.
- **FR-012**: Revealing context or opening a source MUST NOT change the recorded typing accuracy or completion result for the practice item.
- **FR-013**: The reveal-and-advance behavior MUST treat spaces within a correctly completed phrase as part of the phrase, not as the post-completion reveal action.
- **FR-014**: After a practice item is correctly completed, Space and Enter MUST share the same reveal-then-advance state: either key may reveal fallback context on the first press, and either key may advance on the next press.

### Key Entities

- **Practice Item**: A vocabulary word or phrase currently being typed by the learner.
- **Fallback Context**: A sentence associated with a practiced item that shows the item's usage in source material.
- **Fallback Box**: A displayed context and, when available, its source-navigation action.
- **Source**: The original material associated with a fallback context and opened when the learner selects its box.

## Success Criteria

### Measurable Outcomes

- **SC-001**: In usability testing, at least 90% of learners can complete a word, reveal its context, and advance to the next word without assistance on their first attempt.
- **SC-002**: In acceptance tests, the first post-completion Space or Enter reveals context without advancing, and the next Space or Enter advances, in 100% of tested practice flows, including mixed-key sequences.
- **SC-003**: Against a fixed corpus of 20 source-page fixtures with uniquely locatable quotes, at least 19 fixtures MUST produce a fallback sentence containing the exact practiced word or phrase with the correct match range. Ambiguous or unavailable source fixtures are tested separately and MUST produce no fallback card.
- **SC-004**: In all multi-context acceptance tests, distinct available contexts are shown separately and duplicate contexts are not repeated.
- **SC-005**: At least 90% of learners who want to inspect a source can open it by selecting its fallback box without assistance.
- **SC-006**: Revealing or opening context changes neither the recorded accuracy nor the completion outcome for the practice item in 100% of acceptance tests.

## Assumptions

- Context is drawn from the original source page associated with the learner's imported vocabulary and is shown only when the page is available and a sentence containing the practiced text can be identified around the annotation's highlighted location.
- Multiple boxes represent distinct sentence contexts associated with the practiced vocabulary item, including contexts from separate source occurrences. Sentences are deduplicated per item after Unicode Form C normalization, trimming, whitespace-run collapse to one space, and invariant case-insensitive comparison; punctuation remains significant. Duplicate cards retain the first safe source after deterministic URI and annotation-ID ordering.
- A context box opens its associated source at the source's available location; precise in-document positioning is not required.
- If context or a source link is unavailable, practice remains usable and does not block progression.
- Existing correct/incorrect typing feedback and practice result calculations remain unchanged.
- After correct completion, Enter is an alternative to Space for revealing fallback context and advancing; both keys operate on the same two-step sequence.
- For phrases, spaces within the expected phrase are typed as part of that phrase; the two-Space sequence starts only after the phrase is complete.

## Out of Scope

- Changing how vocabulary is imported, selected, or deduplicated.
- Editing or annotating the original source material from the typing experience.
- Adding definitions, translations, quizzes, or new scoring rules.
- Changing practice history or accuracy calculations.
- Requiring every vocabulary item to have source context in order to be practiced.
