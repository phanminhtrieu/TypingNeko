# Data Model: Google Sign-In, Hypothesis API, and Tag Management

## Learner Workspace

Extend the existing learner record to represent an authenticated Google user's private TypingNeko workspace.

| Field | Type | Rules |
|---|---|---|
| Id | UUID | Required; internal primary key used by owned records |
| GoogleSubject | string | Required for normal signed-in workspaces; stable Google OIDC `sub`; unique; never reassigned |
| GoogleEmail | string? | Optional display/contact attribute from a verified claim; not an ownership key |
| DisplayName | string | Optional display name from Google profile, with safe fallback |
| VocabularyTagsJson | string? | `null` means uninitialized; a JSON array, including `[]`, is an explicit setting |
| SettingsJson | string? | Existing serialized application preferences |
| CreatedAtUtc | DateTimeOffset | Required |

**Identity rule**: Resolve the internal learner ID from the authenticated server-side Google `sub`. Never trust a learner ID in a request body or query string to choose a workspace. A unique database index on `GoogleSubject` prevents duplicate workspaces for the same Google account.

**Legacy learner**: Existing single-profile data remains on its current learner ID until an operator-designated Google user is verified using the one-time legacy-owner email bootstrap setting. Bind that workspace to the verified stable `sub` exactly once. Never expose unbound legacy data to arbitrary users.

## HypothesisConnection

One learner-scoped record stores one Hypothesis account connection.

| Field | Type | Rules |
|---|---|---|
| LearnerId | UUID | Required; primary key and foreign key to Learner Workspace |
| HypothesisUserId | string? | Hypothesis profile identity after successful verification |
| IsEnabled | bool | True only when a verified credential is retained |
| ProtectedApiToken | string? | Authenticated-encrypted credential protected by Data Protection; never returned or logged; null after disconnect |
| ConnectedAtUtc | DateTimeOffset? | Set after successful connect or replacement |
| UpdatedAtUtc | DateTimeOffset? | Updated after connect, replacement, or disconnect |

**Invariant**: `IsEnabled` and a non-empty protected credential must agree. Failed connect/replacement leaves the current record unchanged. Disconnect clears the protected credential, but does not delete the learner or any other workspace data.

## Vocabulary Tag Settings

The tag list is owned by a Learner Workspace and has no cross-user sharing.

| Field | Type | Rules |
|---|---|---|
| VocabularyTagsJson | string? | `null` initializes once to `["vocab"]`; `[]` means intentionally no configured tags |
| Tag item | string | Trimmed display name; required; maximum 100 characters; unique within the workspace after invariant case normalization |

**Matching**: an annotation qualifies if any configured tag matches its Hypothesis tags after trim and case normalization. Zero configured tags means no annotation qualifies. New workspaces receive the same initial `vocab` value.

## HypothesisRoom

Existing room records remain learner-owned.

| Field | Type | Rules |
|---|---|---|
| LearnerId | UUID | Required; owner workspace |
| GroupId | string | Required; provider group identifier |
| Name | string | Display name |
| Membership/sync fields | existing | Membership and sync status remain isolated to the owner workspace |

**Key**: `(LearnerId, GroupId)`. Room discovery, counts, and synchronization are restricted to the signed-in learner.

## HypothesisAnnotation

| Field | Type | Rules |
|---|---|---|
| Id | string | Provider annotation ID; required and unique |
| LearnerId | UUID | Required; owner workspace |
| GroupId | string | Required; room scope |
| Uri | string | Source URI |
| HighlightText | string | Candidate highlighted text |
| TagsJson | string | Tags observed on Hypothesis; eligible imported annotation has a configured-tag match |
| UpdatedAtUtc | DateTimeOffset | Provider update time, or last known value |
| LastObservedAtUtc | DateTimeOffset | Updated after successful complete retrieval |

**Data isolation**: Every annotation query/update filters by both learner and selected group. Nonmatching annotation contents are not persisted.

## VocabularyEntry

Existing vocabulary remains room- and learner-owned.

| Field | Type | Rules |
|---|---|---|
| Id | UUID | Required; unique |
| LearnerId | UUID | Required; owner workspace |
| GroupId | string | Required; owning room |
| DisplayText | string | 1–500 characters |
| NormalizedText | string | Nonblank normalization key; unique within learner and room |
| IsActive | bool | Reconciled only by a complete sync of its owning room |
| RemovedAtUtc | DateTimeOffset? | Set when deactivated; row is retained |
| FirstImportedAtUtc | DateTimeOffset | Required |

**Uniqueness**: At most one entry per `(LearnerId, GroupId, NormalizedText)`. All queries and updates enforce workspace ownership.

## PracticeSession and PracticeAttempt

Existing session and attempt entities remain learner-owned. Practice start validates every entry against the authenticated learner and chosen room; session history and display-text snapshots remain private to that learner after a disconnect or tag change.

## Authentication Session

- Google OIDC establishes a secure application cookie session after server-side validation.
- Store the Google `sub` in the authenticated principal; do not use Google tokens as the Hypothesis credential.
- Request only identity claims required for account association/display; no Google access or refresh token is needed.
- Sign-out ends the local session and may complete provider sign-out; it does not disconnect Hypothesis or delete local data.

## State Transitions

- **Authentication**: Anonymous → Google-authenticated session after successful OIDC validation; sign-out/expiry → Anonymous.
- **Workspace**: Google `sub` → one workspace; existing legacy workspace is bound only to the explicitly configured verified owner identity.
- **HypothesisConnection**: Disconnected → Connected only after profile verification; failed replacement preserves prior credential; Connected → Disconnected clears only the protected API credential.
- **Tags**: Uninitialized → `vocab`; initialized collection → add/edit/delete; explicit empty list remains empty across restarts.
- **Room Vocabulary Entry**: Active → Inactive only after complete successful sync of its room; historical practice data is retained.

## Migration and Compatibility

- Add a nullable unique Google subject to Learner during migration; enforce non-null for new authenticated workspaces at the application boundary.
- Add learner-owned credential fields and tag settings; maintain distinct null/uninitialized versus explicit empty tag list.
- Migrate both SQLite and PostgreSQL schemas and snapshots; preserve all existing room, vocabulary, and practice records.
- Bind the legacy fixed learner only after a verified Google identity matches the one-time `Google:LegacyDataOwnerEmail` deployment value. Do not expose unbound legacy rows to other Google accounts. Remove the bootstrap setting after binding.
- Existing `Hypothesis:ApiToken` configuration is not used as a fallback; every learner connects their own key in their authenticated workspace.
- Protect stored Hypothesis credentials using Data Protection; persist and protect its key ring across app/container restarts. On key loss, fail closed and require that learner to reconnect.
