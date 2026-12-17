# Feature Specification: Google Sign-In, Hypothesis API, and Tag Management

**Feature Branch**: `003-hypothesis-api-tag-management`  
**Created**: 2026-12-15  
**Status**: Draft

## User Scenarios & Testing

### User Story 1 - Sign In and Use a Personal Workspace (Priority: P1)

As a person with a Google account, I want to sign in before connecting Hypothesis so that only I can access my own connection, vocabulary, tags, and practice history.

**Why this priority**: The app will be publicly reachable. Google sign-in is the identity boundary for each learner and must be established before collecting a Hypothesis API credential or showing private learning data.

**Independent Test**: Sign in with two different Google accounts, connect a different Hypothesis credential for each, and verify that each account sees only its own rooms, vocabulary, tags, and results. Verify that unauthenticated requests are denied.

**Acceptance Scenarios**:

1. **Given** a visitor is not signed in, **When** they open the app or a protected application route, **Then** they are asked to sign in with Google and cannot view learner data or manage a Hypothesis connection.
2. **Given** a visitor completes Google sign-in, **When** they enter the app for the first time, **Then** the app creates or loads a workspace tied to that Google identity and prompts them to connect their own Hypothesis account before syncing.
3. **Given** two Google users have signed in, **When** either user views or changes connections, tags, rooms, vocabulary, or practice history, **Then** the operation applies only to that user's workspace.
4. **Given** a signed-in user signs out, **When** they revisit a protected route, **Then** the app requires Google sign-in again and does not expose the prior session's data.

### User Story 2 - Connect and Manage a Hypothesis Account (Priority: P1)

As a learner, I want to add, update, and remove my Hypothesis API connection so that I can control which Hypothesis account supplies my vocabulary.

**Why this priority**: Without an active connection the learner cannot import or refresh words from Hypothesis, and the learner needs control over the credential used by the app.

**Independent Test**: Add a valid Hypothesis API credential and verify that the account is identified as connected; replace it with another valid credential; then disconnect and verify that Hypothesis access is disabled while locally retained practice history remains available.

**Acceptance Scenarios**:

1. **Given** no Hypothesis account is connected, **When** the learner submits a valid API credential, **Then** the app verifies it and shows the connected account and connection status without displaying the credential.
2. **Given** a Hypothesis account is connected, **When** the learner replaces the credential with a valid one, **Then** the app verifies the new credential before switching the connection and reports the connected account.
3. **Given** a Hypothesis account is connected, **When** the learner submits an invalid or unreachable credential during setup or replacement, **Then** the app reports the problem and does not replace a previously working connection.
4. **Given** a Hypothesis account is connected, **When** the learner disconnects it, **Then** the app removes its locally stored credential, stops future Hypothesis requests, and retains imported vocabulary and practice history.
5. **Given** no account is connected, **When** the learner opens vocabulary or practice, **Then** the app explains that a connection is needed to refresh Hypothesis vocabulary and does not claim that a sync succeeded.

### User Story 3 - Manage Vocabulary Tags (Priority: P1)

As a learner, I want to add, edit, and delete the tags used to select Hypothesis annotations so that I can choose which of my annotated words are available for practice.

**Why this priority**: The current experience only recognizes `vocab`; learners need to use their own tag names and adjust them as their annotation habits change.

**Independent Test**: Add a new tag, add it to a Hypothesis annotation, sync its room, and verify that the highlighted text becomes available; rename the tag and verify the updated rule is used on the next sync; delete the tag and verify that its annotations no longer qualify unless they match another configured tag.

**Acceptance Scenarios**:

1. **Given** the learner has not changed tag settings, **When** the learner opens tag management, **Then** `vocab` is present as the initial configured tag so existing vocabulary imports continue to work.
2. **Given** a tag name is not already configured, **When** the learner adds it, **Then** it appears in the configured tag list and is used in subsequent room syncs.
3. **Given** a configured tag exists, **When** the learner edits its name to a valid, unused tag name, **Then** the new name replaces the old rule and is used in subsequent room syncs.
4. **Given** a configured tag exists, **When** the learner deletes it, **Then** it is no longer used for future imports and matching annotations are excluded from future practice unless they match another configured tag.
5. **Given** multiple tags are configured, **When** an annotation contains any one or more of those tags, **Then** it qualifies once for import and does not create duplicate vocabulary entries.
6. **Given** the learner adds, edits, or deletes a tag, **When** they view tag management, **Then** the change and any validation error are clearly reported.
7. **Given** a tag name is blank, longer than 100 characters, or duplicates another configured tag after trimming and case normalization, **When** the learner adds or edits it, **Then** the app rejects the change and leaves the configured tags unchanged.

### User Story 4 - Sync and Practice with Configured Tags (Priority: P2)

As a learner, I want room synchronization to use my configured tags so that only vocabulary I have marked for learning is imported and practiced.

**Why this priority**: Credential and tag settings are useful only when their effect is consistent across the existing room-based vocabulary and practice flows.

**Independent Test**: Configure two tags, put matching and non-matching annotations in a room, sync that room, and verify only matching highlighted text is available for that room's practice.

**Acceptance Scenarios**:

1. **Given** a connected account and one or more configured tags, **When** the learner syncs a selected room, **Then** annotations matching the configured tags are imported only into that room.
2. **Given** a matching annotation is found by more than one configured tag, **When** the learner syncs the room, **Then** its vocabulary appears only once in that room.
3. **Given** a tag is edited or deleted, **When** the learner next syncs a room successfully, **Then** vocabulary that no longer matches any configured tag is excluded from that room's active vocabulary without changing another room.
4. **Given** a sync fails or is incomplete, **When** the operation ends, **Then** the app reports the failure and preserves that room's last successfully imported vocabulary.
5. **Given** the learner disconnects Hypothesis, **When** they open an already imported vocabulary list or historical results, **Then** locally available vocabulary and results remain accessible, but new synchronization is unavailable.

## Edge Cases

- A visitor is signed out or the Google identity service cannot complete sign-in: the app shows a safe sign-in error and exposes no learner data or management actions.
- A signed-in Google user has no TypingNeko workspace yet: the app creates a private workspace for that Google identity without reusing another user's Hypothesis connection, tags, vocabulary, or results.
- A user attempts to access another user's room, vocabulary entry, settings, or practice session by changing a request identifier: the app denies the request and returns no other user's data.
- A user's Google email address changes: the existing workspace remains associated with the stable Google account identity, not transferred to another account based only on matching email text.
- A Google session expires while the learner is using the app: protected operations require sign-in again and do not proceed as an anonymous learner.
- A submitted credential is blank, malformed, rejected, or cannot be verified because Hypothesis is unavailable: the app shows a useful error and does not report a successful connection.
- A replacement credential is invalid: the previous working connection remains active until a replacement is verified.
- A tag is blank after trimming, exceeds 100 characters, or duplicates another configured tag without regard to case: the app rejects the change without altering the current list.
- The learner deletes the last configured tag: no annotations qualify for new imports until a tag is added; existing vocabulary remains available until a successful sync reconciles it.
- An annotation matches multiple configured tags: it produces one vocabulary entry, not one per tag.
- A tag change affects only rooms successfully synchronized after the change; unsynced rooms retain their last successful imported vocabulary until their next sync.
- Disconnecting removes the app's stored credential and connection state but does not delete or revoke the API credential from the Hypothesis account itself.
- A synchronization failure after a tag change does not remove previously imported vocabulary or affect another room.
- Existing historical practice results remain readable even if their source annotation no longer matches a configured tag or the account is disconnected.
- Existing unscoped data from before Google sign-in is not exposed to whichever Google user happens to sign in first; it is assigned only to the explicitly designated legacy owner after that identity is verified.

## Requirements

### Functional Requirements

- **FR-001**: The system MUST let the learner add a Hypothesis API credential when no account is connected.
- **FR-002**: The system MUST verify a submitted credential with Hypothesis before marking the account connected and MUST identify the authenticated account after successful verification.
- **FR-003**: The system MUST let the learner replace a connected account's credential and MUST verify the replacement before changing the active connection.
- **FR-004**: The system MUST preserve an existing working connection when a replacement credential cannot be verified.
- **FR-005**: The system MUST let the learner disconnect the Hypothesis account, remove the credential stored by the app, and prevent further Hypothesis synchronization until another credential is connected.
- **FR-006**: The system MUST protect the API credential as confidential information, use it only to access Hypothesis for the learner, and never redisplay it after submission.
- **FR-007**: Disconnecting Hypothesis MUST NOT delete locally imported vocabulary or historical practice results.
- **FR-008**: The system MUST provide `vocab` as an initial configured tag for existing learners and installations.
- **FR-009**: The system MUST let the learner add, edit, and delete configured vocabulary tags.
- **FR-010**: The system MUST reject blank tags, tags longer than 100 characters, and duplicate tags after trimming and case normalization, without changing the existing configuration.
- **FR-011**: The system MUST consider a Hypothesis annotation eligible when it contains at least one configured tag, matching tag names without regard to letter case.
- **FR-012**: The system MUST import eligible highlighted text only once per room, even when an annotation matches multiple configured tags.
- **FR-013**: The system MUST use the current configured tags for subsequent room syncs and MUST limit changes caused by a sync to the selected room.
- **FR-014**: After a successful room sync, the system MUST exclude entries in that room that no longer match any configured tag while retaining historical practice results.
- **FR-015**: The system MUST preserve a room's last successfully imported vocabulary when synchronization fails or is incomplete.
- **FR-016**: The system MUST clearly distinguish a disconnected account, a failed credential verification, a successful connection, a successful sync with matching annotations, and a successful sync with no matches.
- **FR-017**: The system MUST require a successful Google sign-in before showing learner data or accepting any connection, tag, room, vocabulary, or practice operation.
- **FR-018**: The system MUST allow each Google-authenticated user to create and use a separate TypingNeko learner workspace, with their own Hypothesis connection, tags, rooms, vocabulary, and practice history.
- **FR-019**: The system MUST derive the active learner identity from the authenticated Google identity on the server and MUST NOT trust a learner identifier supplied by the browser to select another user's data.
- **FR-020**: The system MUST enforce ownership checks for every protected page and application operation, including routes that read or change rooms, vocabulary, settings, sessions, and results.
- **FR-021**: Signing out of TypingNeko MUST end the local authenticated session without deleting the user's Hypothesis credential, vocabulary, tags, or practice history.
- **FR-022**: The Google sign-in flow MUST NOT ask the learner to provide their Google password to TypingNeko; Hypothesis credentials are entered separately after sign-in.
- **FR-023**: The system MUST associate pre-existing single-learner data only with an explicitly designated, successfully authenticated Google identity and MUST NOT expose that data to an arbitrary first-time Google user.

### Key Entities

- **Google Account**: The authenticated Google identity that owns one private TypingNeko learner workspace.
- **Learner Workspace**: The private TypingNeko profile associated with one Google account and owning that user's Hypothesis connection, tags, rooms, vocabulary, and practice history.
- **Hypothesis Connection**: The learner's verified connection to a Hypothesis account, including whether it is active and the identity of the connected account. The secret credential is not shown to the learner after submission.
- **Vocabulary Tag**: A learner-configured tag name that determines whether Hypothesis annotations qualify for vocabulary import.
- **Hypothesis Annotation**: An annotation and its highlighted text and tags, considered for import according to the learner's configured tag list.
- **Room Vocabulary Entry**: A unique highlighted word or phrase imported from an annotation into one Hypothesis room and made available for practice.
- **Practice History**: Past sessions and attempts retained independently from the current connection and tag configuration.

## Success Criteria

### Measurable Outcomes

- **SC-001**: At least 90% of learners can connect a valid Hypothesis account and identify its connection status without assistance on their first attempt.
- **SC-002**: At least 95% of invalid credential submissions are clearly reported without replacing a previously working connection.
- **SC-003**: At least 90% of learners can add, rename, and delete a vocabulary tag without assistance in usability testing.
- **SC-004**: In all acceptance tests, annotations with any configured tag are eligible for import, and annotations with no configured tags are not.
- **SC-005**: Repeated syncs produce no duplicate room vocabulary entries, including when an annotation matches multiple configured tags.
- **SC-006**: After a successful sync following a tag change, each affected room's active vocabulary reflects the configured tags, while every other unsynced room remains unchanged.
- **SC-007**: In all acceptance tests, disconnecting Hypothesis prevents later syncs but preserves existing vocabulary and historical practice results.
- **SC-008**: At least 90% of learners correctly understand whether their account is connected and whether the latest room sync succeeded, failed, or found no matching annotations.
- **SC-009**: In all access-control tests, unauthenticated requests are denied and one Google user's requests cannot read or modify another user's connection, tags, rooms, vocabulary, or practice history.
- **SC-010**: At least 90% of first-time users can complete the flow from Google sign-in through Hypothesis connection to their first practice attempt without assistance.
- **SC-011**: In all migration tests, pre-existing vocabulary and practice data is visible only to the designated legacy owner and never to another Google account.

## Assumptions

- Any person with a successfully authenticated Google account may create a TypingNeko workspace; each Google identity has exactly one private workspace in this feature.
- The authenticated Google account determines ownership of the TypingNeko workspace; email address is display/contact information and is not the sole ownership key.
- Each TypingNeko workspace connects one Hypothesis account at a time; users may replace or disconnect that account without affecting another workspace.
- Google sign-in establishes the TypingNeko user session; the learner separately provides a Hypothesis API credential for annotation access.
- “Hypothesis API” refers to the learner's personal Hypothesis API credential, and “login/logout” means connecting or disconnecting that credential in TypingNeko.
- The app verifies access by confirming that Hypothesis recognizes the credential and returns an account identity; no separate password-based Hypothesis login is introduced.
- The initial configured tag is `vocab`, preserving current behavior. A later learner may configure any number of tags.
- Tag matching ignores letter case and surrounding whitespace; configured labels are trimmed, limited to 100 characters, and unique without regard to case.
- An annotation qualifies when it has any configured tag (OR behavior), not only when it has every configured tag.
- Adding, editing, or deleting a tag changes the local import rule; it does not edit tags on Hypothesis annotations themselves.
- Vocabulary affected by changed tag rules is reconciled per room only after that room completes a successful sync; historical practice results are retained.
- Disconnecting removes the credential from TypingNeko but does not revoke it from Hypothesis; the learner manages revocation at Hypothesis if desired.

## Out of Scope

- Creating, editing, or deleting tags on Hypothesis annotations from TypingNeko.
- Revoking or regenerating the API credential on the Hypothesis website.
- Connecting multiple Hypothesis accounts to one Google-owned workspace.
- Changing Hypothesis room membership, room organization, or the existing room-by-room synchronization behavior.
- Changing how highlighted text is converted into vocabulary or how typing practice and results work.
