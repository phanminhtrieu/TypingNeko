# Feature Specification: Hypothesis Vocabulary Typing Practice

**Feature Branch**: `001-hypothesis-vocab-practice`  
**Created**: 2026-12-14  
**Status**: Draft

## User Scenarios & Testing

### User Story 1 - Practice a Tagged Vocabulary Word (Priority: P1)

As an English learner, I want words that I highlight and tag in Hypothesis to appear in my typing practice so that I can learn vocabulary in the context of words I have already selected.

**Why this priority**: This is the core learning loop and the primary reason for using the website.

**Independent Test**: A learner adds a Hypothesis highlight tagged `vocab`, opens the typing website, and can select that word for a typing session without manually re-entering it.

**Acceptance Scenarios**:

1. **Given** the learner has a Hypothesis annotation containing a highlighted word and the tag `vocab`, **When** the learner opens or refreshes the typing practice experience, **Then** the word is available in the vocabulary list.
2. **Given** a tagged word is available, **When** the learner starts a typing test, **Then** the word is displayed for typing and checked character by character.
3. **Given** the learner types the word incorrectly, **When** the learner compares the typed text with the expected word, **Then** the system identifies incorrect characters and allows another attempt.

### User Story 2 - Review and Choose Vocabulary (Priority: P2)

As an English learner, I want to review and manage the vocabulary imported from Hypothesis so that I can practice relevant words and avoid repeated or unwanted entries.

**Why this priority**: A manageable vocabulary list improves consistency and prevents duplicate or irrelevant test content.

**Independent Test**: A learner views imported words, removes an unwanted word, and starts a session containing only the remaining words.

**Acceptance Scenarios**:

1. **Given** multiple tagged annotations exist, **When** the learner opens the vocabulary list, **Then** the learner can see each unique word and its source annotation.
2. **Given** a vocabulary entry is unwanted, **When** the learner removes it, **Then** it is no longer included in future typing tests.
3. **Given** the same word is tagged in multiple Hypothesis annotations, **When** imports are refreshed, **Then** the vocabulary list contains the word only once.

### User Story 3 - Track Typing Practice Progress (Priority: P3)

As an English learner, I want to see how accurately and quickly I type my imported vocabulary so that I can identify improvement over time.

**Why this priority**: Feedback motivates regular practice and helps the learner focus on difficult words.

**Independent Test**: A learner completes a typing session and can view session-level and word-level results.

**Acceptance Scenarios**:

1. **Given** the learner completes a typing test, **When** the results are displayed, **Then** the learner can see accuracy and completion time.
2. **Given** a word has been practiced before, **When** the learner completes additional attempts, **Then** the learner can see whether their most recent accuracy and timing improved.
3. **Given** practice results are saved, **When** the learner returns later, **Then** previous session results remain available.

### Edge Cases

- Hypothesis annotations contain a phrase instead of a single word: the learner receives a prompt to confirm whether the full phrase or a selected word should be used.
- A highlighted term contains punctuation, spacing, capitalization, or special characters: punctuation is preserved for display while whitespace is normalized for matching.
- The Hypothesis account has no annotations with the `vocab` tag: the vocabulary list is empty and the learner receives a clear action to add one.
- A Hypothesis annotation is deleted or loses the `vocab` tag: it is removed from future imports, while the learner's historical practice results remain available.
- Duplicate words differ only by capitalization: they are treated as the same vocabulary entry and one preferred display form is retained.
- An annotation cannot be retrieved temporarily: the learner receives a clear status message and the last successfully imported vocabulary remains usable.
- The learner has no vocabulary available: the typing test does not start and explains how to add tagged words.

## Requirements

### Functional Requirements

- **FR-001**: The system MUST allow a learner to connect their own Hypothesis account or provide an authenticated access source for importing their annotations.
- **FR-002**: The system MUST retrieve annotations that contain the tag `vocab` and identify the highlighted text as candidate vocabulary.
- **FR-003**: The system MUST convert highlighted text into usable typing-test entries and reject or flag annotations that contain no highlighted text.
- **FR-004**: The system MUST present imported vocabulary entries in a searchable list.
- **FR-005**: The system MUST allow the learner to include or exclude individual vocabulary entries in a practice session.
- **FR-006**: The system MUST allow the learner to remove an entry from their practice vocabulary list without deleting the original Hypothesis annotation.
- **FR-007**: The system MUST deduplicate vocabulary entries case-insensitively while preserving a readable display form.
- **FR-008**: The system MUST refresh imported entries when the learner explicitly requests a sync or reloads a practice session.
- **FR-009**: The system MUST display a selected vocabulary entry and require the learner to type it exactly as presented, with character-level feedback.
- **FR-010**: The system MUST let the learner retry an incorrectly typed entry during the same session.
- **FR-011**: The system MUST report words attempted, words completed, accuracy, and elapsed time after a practice session.
- **FR-012**: The system MUST persist learner settings and practice history for later visits.
- **FR-013**: The system MUST retain historical practice results even when an imported vocabulary entry is later removed or changed.
- **FR-014**: The system MUST clearly indicate when Hypothesis synchronization succeeds, fails, or has no matching annotations.
- **FR-015**: The system MUST preserve the learner's access credentials and personal vocabulary data according to the site's privacy and account expectations.

### Key Entities

- **Learner**: A person who practices typing and owns or manages imported English vocabulary.
- **Hypothesis Annotation**: A Hypothesis highlight and its associated metadata, including highlighted text and tags.
- **Vocabulary Entry**: A unique word or phrase imported from an annotation and available for practice.
- **Practice Session**: A set of selected vocabulary entries attempted within one typing session.
- **Practice Attempt**: A learner's typed response for one vocabulary entry, including accuracy and elapsed time.
- **Practice Result**: The aggregate outcome of a completed practice session.

## Success Criteria

### Measurable Outcomes

- **SC-001**: At least 95% of valid Hypothesis annotations tagged `vocab` appear in the learner's vocabulary list within 30 seconds of a successful sync.
- **SC-002**: A learner can add a new tagged word in Hypothesis and use it in a typing test after a sync in under 2 minutes.
- **SC-003**: In usability testing, at least 90% of first-time learners complete the flow from account connection through a first typing attempt without assistance.
- **SC-004**: Duplicate imports represent no more than 1% of entries in the vocabulary list across repeated syncs.
- **SC-005**: Character-level feedback identifies each incorrect typed character and allows a successful retry without restarting the session.
- **SC-006**: Learners can review accuracy, elapsed time, and progress for prior sessions after reopening the website.
- **SC-007**: At least 90% of users correctly understand whether a sync succeeded, failed, or found no matching vocabulary after their first use.

## Assumptions

- The learner uses a Hypothesis account and has permission to access the annotations containing vocabulary tags.
- The primary tag is `vocab`; tag matching is case-insensitive for imports.
- Sync is explicit or occurs on page reload; the first version does not require real-time browser synchronization.
- Hypothesis annotations may contain one word or a short phrase, and phrase handling is simplified by presenting a confirmation before it enters a test.
- Punctuation and capitalization are preserved for display, but matching and deduplication are normalized.
- Existing practice data remains available to the learner even if synchronization is unavailable.

## Out of Scope

- Creating or modifying Hypothesis annotations from the typing website.
- Teaching grammar, definitions, translations, or quizzes beyond typing selected vocabulary.
- Automatically discovering vocabulary tags other than `vocab`.
- Native mobile applications or browser extensions outside Hypothesis.
- Offline synchronization or conflict resolution across multiple devices in the first release.
