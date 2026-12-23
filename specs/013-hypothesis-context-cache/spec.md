# Feature Specification: Hypothesis Context Cache

**Feature Branch**: `013-hypothesis-context-cache`

**Created**: 2026-12-22

**Status**: Draft

**Input**: User description: "I want to store Hypothethis context to db for fast return context. The first time -> fetch -> store into db; the second time -> extract from db (no depen hypothesis' API)"

## Clarifications

### Session 2026-12-22

- Q: How long should successfully retrieved context remain reusable? → A: Keep available context in the database until a successful room sync changes its source URI, highlighted text, or quote selectors; repeated reads do not expire it.
- Q: How should a successful room sync refresh context? → A: Invalidate context only for annotations whose source identity or quote selectors changed, and retrieve the updated source context lazily on the next context request. Failed syncs leave the saved context unchanged. Unchanged source pages are not re-fetched during sync.
- Q: Where does an uncached context come from in the existing application? → A: Extract it from the original source webpage using the locally stored Hypothesis annotation and quote selectors; context resolution does not call the Hypothesis API.
- Q: When must saved context be loaded relative to typing? → A: Preload reusable saved contexts before accepting typing input, so a saved context displays immediately when its word is completed; this may add a short wait before practice begins.

## User Scenarios & Testing

### User Story 1 - Load and Save Context (Priority: P1)

As a learner, I want context for my vocabulary to be extracted from its Hypothesis annotation's source page and saved the first time I request it so that it is available for future practice without repeating the lookup.

**Why this priority**: A durable local copy is required before subsequent requests can be served quickly and independently of Hypothesis availability.

**Independent Test**: Request context for a vocabulary item with no saved context, verify the original source page is fetched and the returned context is saved, and verify that the learner can see it in the current flow.

**Acceptance Scenarios**:

1. **Given** a learner requests context that has not been saved before and its original source page is available, **When** the request is made, **Then** the system extracts the context, saves it for that learner and its room, and displays it.
2. **Given** the initial source-page lookup fails and no full saved context exists, **When** the learner requests context, **Then** the system reports the limitation and uses a selector-derived quote excerpt as the durable fallback when available; if no usable excerpt exists, the system allows a later retry.
3. **Given** context is successfully retrieved and saved, **When** the learner returns to that vocabulary item, **Then** the saved context is available for reuse.

### User Story 2 - Reuse Saved Context (Priority: P1)

As a learner, I want previously loaded context to be returned from TypingNeko's database so that I can view it again without depending on a Hypothesis API request.

**Why this priority**: Avoiding repeat external requests is the main performance and availability benefit requested.

**Independent Test**: Load and save context once, make Hypothesis unavailable, then request the same context again and verify it is displayed from the saved copy without an external request.

**Acceptance Scenarios**:

1. **Given** context for the learner's vocabulary item is saved, **When** the learner requests it again, **Then** the system returns the saved context without contacting Hypothesis.
2. **Given** saved context exists and Hypothesis is unavailable or the learner's Hypothesis connection is temporarily unusable, **When** the learner requests that context, **Then** the saved context is still displayed.
3. **Given** a learner requests context that is not in the saved data, **When** the request is made, **Then** the system extracts it from the original source page using the stored annotation and saves the result if extraction succeeds.
4. **Given** a practice session contains reusable saved context, **When** the learner begins typing, **Then** the context is loaded before input is accepted and is displayed immediately after the word is completed.

### User Story 3 - Refresh and Protect Saved Context (Priority: P2)

As a learner, I want saved context refreshed through a successful explicit synchronization and kept separate from other learners' data so that it remains useful without exposing another person's annotations.

**Why this priority**: Cached content must remain aligned with successful synchronization while respecting the existing private workspace boundary.

**Independent Test**: Change an annotation's source URI or quote selectors, perform a successful room synchronization, and verify the next context request resolves the updated source; verify another learner cannot access it. Repeat with a failed synchronization and verify the previous saved context remains available.

**Acceptance Scenarios**:

1. **Given** a room synchronization completes successfully and changes an annotation's source URI, highlighted text, or quote selectors, **When** the learner next requests context for that item, **Then** the system retrieves and saves context for the updated source before returning it.
2. **Given** a room synchronization fails, **When** the learner requests a context that was previously saved, **Then** the previous saved context remains available and is not replaced with incomplete data.
3. **Given** two learners have vocabulary items with the same text, **When** either learner requests context, **Then** each receives only context associated with their own workspace and room.
4. **Given** a learner disconnects Hypothesis after context has been saved, **When** they revisit an already-saved context, **Then** the saved context remains available; an uncached context may still be resolved from its stored annotation if the original source page is reachable.

### Edge Cases

- A saved context is missing, incomplete, or cannot be read: treat it as a cache miss and attempt the normal retrieval flow; do not present partial data as complete.
- The original source page is unavailable on an initial cache miss: show a clear recoverable state and use the persisted annotation quote selectors to build a durable excerpt when possible; if no usable excerpt can be built, preserve the ability to retry.
- A successful synchronization changes an annotation's source URI, highlighted text, or quote selectors: invalidate only that annotation's saved context and lazily retrieve the updated context on the next request.
- A synchronization fails or is interrupted: retain the last successfully saved context.
- A vocabulary word or phrase appears in multiple annotations or sources: preserve the distinct contexts associated with that vocabulary item without mixing contexts from different rooms or learners.
- A learner has disconnected Hypothesis: saved context remains readable, and uncached context may still be retrieved from the original source page using the already-imported annotation, without reconnecting Hypothesis.
- Two learners use identical vocabulary text or source identifiers: their saved contexts remain isolated by workspace ownership.

## Requirements

### Functional Requirements

- **FR-001**: When a learner requests context that is not already saved, the system MUST retrieve available context from the original source webpage using the locally stored Hypothesis annotation and its quote selectors; context resolution MUST NOT require a Hypothesis API request.
- **FR-002**: After a successful first retrieval, the system MUST persist the retrieved context in the application database, associated with the owning learner, room, and source annotation or other stable source identity.
- **FR-003**: When saved context is available for a learner's request, the system MUST return it from the application database and MUST NOT make a Hypothesis API request for that context.
- **FR-004**: A saved context MUST remain available when Hypothesis is unavailable or disconnected, provided the learner remains authorized to access the owning workspace.
- **FR-005**: When no saved full context exists, the system MUST attempt source-page context extraction; if retrieval fails, it MUST use a valid persisted quote-selector excerpt as the durable fallback when available, otherwise report a recoverable unavailable state and allow retry without storing fabricated context.
- **FR-006**: After a successful room synchronization changes an annotation's source URI, highlighted text, or quote selectors, the system MUST refresh that annotation's saved context on its next context request; a failed or incomplete synchronization MUST leave saved context unchanged.
- **FR-007**: The system MUST scope each saved context to its owning learner and room, and MUST enforce existing workspace ownership rules when reading or refreshing it.
- **FR-008**: The system MUST preserve the context text and source information needed by existing vocabulary and typing-context experiences.
- **FR-009**: The system MUST NOT require an active Hypothesis API connection to read context already saved for the learner.
- **FR-010**: The system MUST distinguish a missing cached context from a temporarily unavailable external retrieval so the learner can understand whether retrying may help.
- **FR-011**: The system MUST keep existing vocabulary eligibility, context presentation, and practice behavior unchanged apart from serving saved context and refreshing it after successful synchronization.
- **FR-012**: Before accepting typing input for a practice session, the system MUST load reusable saved contexts for its practice items so that a cache hit can be displayed immediately when its word is completed; the learner MAY experience a short wait before typing begins.

### Key Entities

- **Learner Workspace**: The private application workspace that owns a learner's Hypothesis connection, rooms, vocabulary, and saved context.
- **Hypothesis Context**: The text and source details associated with a vocabulary annotation that are needed to display its usage in the existing practice experience.
- **Saved Context**: A successfully retrieved Hypothesis Context retained for reuse and associated with its learner, room, and stable source identity.
- **Room Synchronization**: The learner's explicit refresh of one Hypothesis room, with a success or failure outcome that determines whether related saved context may be refreshed.

## Success Criteria

### Measurable Outcomes

- **SC-001**: In 100% of acceptance tests for an existing saved context, the learner can retrieve and view it without contacting Hypothesis.
- **SC-002**: At least 95% of requests for saved context display the context within one second under normal application conditions, including when Hypothesis is unavailable.
- **SC-003**: In 100% of first-load acceptance tests where source-page extraction succeeds, the returned context is saved and is available on the next request when Hypothesis is unavailable.
- **SC-004**: In all synchronization tests, successful synchronization updates saved context for affected items, while failed or incomplete synchronization preserves the last successful context.
- **SC-005**: In all ownership tests, a learner cannot retrieve another learner's context, including when both learners have identical vocabulary text.
- **SC-006**: At least 90% of learners in usability testing can distinguish a saved context from a context that could not be loaded and know when retrying is appropriate.
- **SC-007**: In 100% of practice acceptance tests with reusable saved context, the context is ready before typing input is enabled and appears without a context-loading delay after correct word completion.

## Assumptions

- “Context” means the source text and related source information already used or intended for the existing vocabulary and typing-context experience, not a new type of generated learning content.
- The first request for a given learner, room, and source retrieves context from the original source webpage using the already-imported annotation. It stores a full sentence on success; if extraction fails, it can reuse the already-persisted quote selectors to build a durable excerpt. Subsequent reads use the stored full sentence or excerpt without contacting Hypothesis or the source page.
- Cached context remains available through temporary Hypothesis outages and after a learner disconnects Hypothesis, while existing workspace authorization remains required.
- Available context remains reusable until a successful room synchronization changes the annotation's source URI, highlighted text, or quote selectors. Such a change invalidates only that annotation's context for lazy refresh on the next request; failed or incomplete synchronization does not invalidate saved context. Unchanged source pages are not polled for external content changes.
- Existing room-scoped synchronization and vocabulary ownership rules remain in effect.

## Out of Scope

- Changing how Hypothesis annotations qualify as vocabulary or how rooms are synchronized.
- Changing the current presentation of context or adding generated definitions, translations, or explanations.
- Replacing the existing Hypothesis connection, authentication, or workspace ownership model.
- Removing or changing the existing explicit synchronization flow.
