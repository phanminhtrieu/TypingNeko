# Research: Hypothesis Room Vocabulary Sync

## Decision: Discover joined groups through the authenticated profile-groups endpoint

**Decision**: First call Hypothesis API v1 `GET /api/profile` with the server-side bearer token and require a non-null `userid`; then call `GET /api/profile/groups` to retrieve that authenticated user's memberships. Map each returned group's `id` and `name` (and optionally `type`/`scoped`) into the dashboard room model. Only treat a successful empty groups array as no memberships after profile authentication is verified. A missing `userid`, non-success response, malformed payload, or network error is an authentication/membership retrieval failure, not an empty membership list.

**Rationale**: The upstream Hypothesis implementation documents this endpoint as returning all groups for which the current user is a member, regardless of type, and its functional tests confirm returned `id` and group properties. However, the endpoint also returns an empty list when unauthenticated, while `/api/profile` reports `userid: null`; verifying profile identity first distinguishes a real empty membership list from a bad/missing token. This is a more direct membership list than `/api/groups`, which returns request-context groups and may include public/world or scoped groups.

**Alternatives considered**:
- `GET /api/groups`: can contain request-context group choices beyond membership; rejected for the dashboard's “joined rooms” meaning.
- `/api/search` over a configured list of group IDs: cannot discover memberships and would require retaining manually configured group lists.

**Evidence**: Hypothesis upstream source `h/views/api/profile.py` documents the endpoint and membership semantics; `tests/functional/api/profile_test.py` verifies `id`, `name`, `scoped`, and `type` fields, empty groups when unauthenticated, and a null profile `userid` for an invalid token. References: https://github.com/hypothesis/h/blob/main/h/views/api/profile.py and https://github.com/hypothesis/h/blob/main/tests/functional/api/profile_test.py.

## Decision: Treat a Hypothesis group ID as the room identity

**Decision**: Persist provider group ID as the stable room key and group name as mutable display metadata. Keep historical room records and mark membership state rather than deleting them when a group disappears from the current membership response.

**Rationale**: Names can change or be absent; provider IDs distinguish rooms across renames. Retaining records supports historical practice and prevents implicit reassignment.

**Alternatives considered**:
- Use group name as identity: rejected because names are not stable or unique.
- Delete rooms no longer returned: rejected because that would break vocabulary and historical references.

## Decision: Store vocabulary per learner and group

**Decision**: Scope a vocabulary entry and its normalized-text uniqueness to `(LearnerId, GroupId, NormalizedText)`. Persist group ID on source annotations. The same normalized word may therefore have distinct per-room entries and can be removed or reactivated independently.

**Rationale**: The requirement says words and removal state are separated per room. Current learner-wide uniqueness and stale-entry reconciliation would otherwise merge room duplicates and deactivate other rooms' entries.

**Alternatives considered**:
- One learner-wide vocabulary row with multiple room memberships: rejected for this MVP because removal and sync reconciliation become ambiguous; per-room entries align directly with independent room behavior.
- Maintain one shared entry and filter by annotation: rejected because practice attempts and removal state would no longer be room-specific.

## Decision: Sync exactly one validated group and preserve last good data

**Decision**: The user selects one listed group. Before syncing, refresh/validate membership for that group, then query annotations using that group ID. Update that group's sync status only. Reconcile stale annotations/entries only for that group after a complete successful search. On API, membership, or paging failure, preserve its last successful vocabulary; never affect other rooms.

**Rationale**: This enforces the product's central “avoid sync all rooms” requirement and prevents a partial or failed response from appearing as an empty successful sync.

**Alternatives considered**:
- Sync all discovered groups in one dashboard request: explicitly out of scope and violates user control.
- Reconcile all learner entries after each group search: current behavior, but it would deactivate words from every other room.
- Delete entries absent from a failed response: rejected; only a complete successful result is authoritative.

## Decision: Carry group context through vocabulary and practice

**Decision**: Room links establish a selected group context. Vocabulary queries/updates and practice-session creation use that group; practice selection must reject entries from another group. New sessions retain the selected group ID, while prior sessions remain readable without retroactively guessed room attribution.

**Rationale**: Sync separation alone does not ensure the learner practices the chosen room. Session attribution supports room-specific histories later and the spec's requirement to retain source context.

**Alternatives considered**:
- Filter only the dashboard counts but keep global practice: rejected because words would still be mixed.
- Guess historical session group based on current entry ownership: rejected because legacy records lack source group data and entries can be changed over time.

## Decision: Use an additive migration with idempotent legacy assignment

**Decision**: Add room fields/tables and room-scoped indexes without deleting existing rows. The migration can mark old rows with a stable legacy sentinel; startup migration/backfill maps these rows to the currently configured `Hypothesis:GroupId` when available. If absent, keep them associated with an explicit legacy/unassigned room until the learner configures or chooses a group. Keep historical sessions intact; new sessions store group scope.

**Rationale**: The existing database does not store the old configured group ID, so a migration alone cannot know which group produced old vocabulary. Runtime configuration is available at startup and provides the only reliable source when present.

**Alternatives considered**:
- Delete or recreate existing vocabulary: rejected due to data loss.
- Assume all old data came from a fixed public/default group: rejected because it can misattribute private data.
- Require manual re-import before app startup: rejected because it makes existing vocabulary unavailable and risks losing user continuity.

## Decision: Keep the current single-learner and credential model

**Decision**: Do not add application authentication or change token storage. Continue reading the Hypothesis API token server-side from configuration/user secrets.

**Rationale**: The current app is a single local profile and the feature is about room selection, not account management.

**Alternatives considered**:
- Multi-user OAuth/account flows: out of scope and not needed for this personal MVP.
- Browser-held API token: rejected because it exposes credentials to the client.