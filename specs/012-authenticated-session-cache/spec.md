# Feature Specification: Authenticated Session Metadata Cache

**Feature Branch**: `012-authenticated-session-cache`

**Created**: 2026-12-21

**Status**: Draft

**Input**: User description: "I want to store all meta data and the data do not have too much change in to cookies (follow with login certificate) -> improve perfomance and reduce unnessesary roundtrip."

## Clarifications

### Session 2026-12-21

- Q: Which application data should be cached beyond the required authenticated identity? → A: Aggregate vocabulary counts only, refreshed after a successful Sync; do not cache per-word records.
- Q: Should cached vocabulary counts be overall or room-specific? → A: Cache a separate aggregate count for each room.
- Q: What should each room's vocabulary count include, and which changes refresh it? → A: Count active entries; refresh after Sync and activation/deactivation.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Reuse Room Vocabulary Counts (Priority: P1)

As a signed-in learner, I want each room's aggregate vocabulary count to accompany my authenticated session so that protected pages can show the summary without repeatedly requesting it.

**Why this priority**: Avoiding repeated metadata lookups is the primary requested performance improvement.

**Independent Test**: Sign in, open protected pages that show room vocabulary counts, and verify the counts are available from the authenticated session without additional count-only requests and are isolated to the signed-in learner.

**Acceptance Scenarios**:

1. **Given** a learner has successfully signed in and session counts are current, **When** they open a protected page that shows a room's vocabulary count, **Then** the page can use the count without a separate count-only round trip.
2. **Given** two different learners are signed in, **When** each opens a page using cached room counts, **Then** each sees only counts belonging to their own authenticated account.
3. **Given** a room's count is not available in the session, **When** a protected page needs it, **Then** the system retrieves the authoritative count through the normal authenticated flow and does not invent a value or expose another learner's count.

### User Story 2 - Keep Active Vocabulary Counts Current (Priority: P1)

As a signed-in learner, I want each room's active vocabulary count in my session to refresh after Sync or when I activate/deactivate an entry so that the displayed total stays current without a separate count request.

**Why this priority**: Keeping the summary aligned with the active entries preserves the value of the cache without requiring per-word data in the cookie.

**Independent Test**: Record a room's current active-entry count, then perform a successful Sync and an activation/deactivation; verify the count updates after each operation without changing counts for other rooms.

**Acceptance Scenarios**:

1. **Given** a learner completes a successful Sync for a room, **When** the next protected page uses that room's active vocabulary count, **Then** it reflects the count from that Sync and counts for other rooms remain separate.
2. **Given** a learner activates or deactivates a vocabulary entry, **When** the next protected page uses that room's count, **Then** the count reflects the change.
3. **Given** Sync fails, **When** the learner returns to a protected page, **Then** the session does not present counts from the failed Sync as current.

### User Story 3 - End and Recover Session Data Safely (Priority: P1)

As a learner, I want cached metadata to be tied to my authenticated session and discarded when that session ends so that performance improvements do not weaken privacy or account isolation.

**Why this priority**: Session-bound metadata must not survive as usable data for a different account or as a substitute for authentication.

**Independent Test**: Sign in, verify cached metadata is available, sign out or expire the session, and verify protected access is denied; sign in as another learner and verify only that learner's metadata is used.

**Acceptance Scenarios**:

1. **Given** a learner signs out or the authenticated session expires, **When** a protected page is opened, **Then** cached metadata alone does not grant access and the learner must authenticate again.
2. **Given** one learner signs out and another signs in using the same browser, **When** a protected page is opened, **Then** no cached metadata from the first learner is shown or used for the second learner.
3. **Given** the session metadata is invalid, tampered with, expired, or too large to be carried safely, **When** the system handles a protected request, **Then** it fails closed for authentication and retrieves eligible metadata through the normal authenticated flow rather than trusting invalid or partial cached values.

### Edge Cases

- A room's active vocabulary changes through Sync or activation/deactivation during an active session: after the operation succeeds, the count for that room is refreshed; counts for other rooms remain unchanged.
- The cookie or session metadata is missing, malformed, expired, or cannot be validated: cached values are not trusted, and the normal authenticated retrieval path is used where the user remains authenticated.
- The per-room count map becomes too large for safe cookie transport: the system omits the map and retrieves counts through the normal authenticated flow without truncating values or failing sign-in.
- A learner signs out and another account signs in in the same browser: the new account receives no prior account's cached metadata.
- A frequently changing or permission-sensitive value is mistakenly considered for caching: it remains authoritative outside the cached metadata and is checked when required.
- The browser blocks or does not preserve cookies: the system continues through the normal authenticated retrieval path or asks the learner to authenticate; it does not treat browser-stored metadata as proof of identity.
- An authoritative count lookup fails: the system provides a clear recoverable state and does not substitute stale, cross-account, or fabricated values.
- Sync fails: the session does not mark new vocabulary counts as current based on the failed operation.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: After successful authentication, the system MUST make the aggregate vocabulary count for each learner-owned room available as part of the authenticated session, alongside the identity and workspace context required for authentication.
- **FR-002**: For a protected page whose required room count is present and valid in the authenticated session, the system MUST avoid a separate count-only round trip.
- **FR-003**: The system MUST bind cached metadata to the same verified learner identity and authenticated session that established it; it MUST NOT accept cached metadata by itself as proof of identity or authorization.
- **FR-004**: The system MUST protect cached metadata against unauthorized reading or modification and MUST use the existing authenticated-session expiration and sign-out behavior to limit its lifetime.
- **FR-005**: The system MUST refresh the cached active-vocabulary count for a room after a successful Sync of that room or a successful activation/deactivation in that room, and MUST NOT represent counts from a failed Sync as current.
- **FR-006**: The system MUST load each room's active-vocabulary count from its authoritative source after successful authentication and when the learner explicitly refreshes the relevant data.
- **FR-007**: The system MUST NOT cache passwords, authentication provider secrets or tokens, Hypothesis credentials, bulk vocabulary or annotation content, or values whose freshness is required for a permission or security decision.
- **FR-008**: The system MUST limit cached content to values that fit within safe browser cookie transport limits; when a value cannot safely fit, the system MUST use the normal authenticated retrieval path rather than silently truncating it or preventing sign-in.
- **FR-009**: When cached metadata is absent, invalid, expired, or unavailable, the system MUST retrieve the needed value from its authoritative source through the normal authenticated flow or present a recoverable error; it MUST NOT expose another learner's data.
- **FR-010**: On sign-out, session expiration, or account change, the system MUST invalidate the cached metadata for the ended session before any subsequent protected content is shown.
- **FR-011**: The system MUST keep the existing sign-in, authorization, account ownership, and sign-out behavior unchanged apart from using eligible cached metadata to avoid redundant retrievals.
- **FR-012**: Beyond the identity and workspace context required for authentication, application data cached in the session MUST be limited to a separate count of active vocabulary entries for each room; it MUST NOT include individual vocabulary records, tag lists, or room lists.

### Key Entities *(include if feature involves data)*

- **Authenticated Session**: The verified association between a signed-in learner and their protected application access, with an existing expiration and sign-out lifecycle.
- **Session Metadata**: A bounded set of per-room active-vocabulary counts associated with one authenticated session, alongside the identity and workspace context required for authentication; it excludes per-word content and room/tag lists.
- **Aggregate Vocabulary Count**: A summary number of active vocabulary entries for one room, refreshed from authoritative data after Sync or activation/deactivation without placing individual records in the session.
- **Authoritative Vocabulary Count**: The current active-entry total for one room used to initialize or refresh its session count.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: For 100% of protected-page acceptance cases where the required room count is present and valid in the session, no separate count-only round trip is needed to display that page.
- **SC-002**: Across representative protected-page navigation flows, count-only round trips are reduced by at least 80% compared with the current flow for repeated reads of the same room counts.
- **SC-003**: In all Sync and vocabulary activation/deactivation acceptance tests, a successful operation updates that room's active-entry count for the next protected page; failed Syncs are never represented as successful count updates.
- **SC-004**: In all security acceptance tests, cached metadata alone never grants access, and sign-out, session expiry, and account switching do not expose another account's data.
- **SC-005**: In all oversized, invalid, or unavailable-cache acceptance tests, sign-in and protected access remain recoverable through the normal authenticated flow without truncated or fabricated metadata.
- **SC-006**: At least 90% of learners in usability testing report that protected pages display the information they need without noticeable redundant loading after sign-in.
- **SC-007**: In all Sync and vocabulary activation/deactivation acceptance tests, each room's active-entry count in the session matches authoritative data; counts for other rooms remain separate, and failed Syncs do not mark unconfirmed counts as current.

## Assumptions

- “Login certificate” means the application's existing verified authenticated session established through Google sign-in, not a new identity credential or a browser-stored profile record.
- Beyond the identity and workspace context needed for authentication, the selected application data is one active-vocabulary count per room. Counts are refreshed after authentication, successful Sync, and successful activation/deactivation; per-word vocabulary, tag lists, and room lists remain outside the cookie.
- Existing sign-in lifetime, sign-out, ownership, and authorization rules remain authoritative and are not extended by cached metadata.
- If per-room counts cannot safely fit in the session cookie or require fresher data, they remain outside the cookie and are retrieved through the existing authenticated flow rather than compromising correctness or security.

## Out of Scope

- Changing Google sign-in, session lifetime, or account ownership rules.
- Caching Google or Hypothesis credentials, access tokens, or other authentication secrets.
- Caching bulk vocabulary, annotation text, practice history, or other large changing datasets in cookies.
- Changing the authoritative source or persistence rules for account and workspace metadata.
- Removing authenticated server checks for operations that require current permissions or data.
