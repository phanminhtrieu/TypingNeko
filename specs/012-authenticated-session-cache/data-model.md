# Data Model: Authenticated Session Metadata Cache

This feature adds no persisted database entity or migration. Cached counts are a bounded snapshot carried in the existing authenticated session ticket; the vocabulary tables remain authoritative.

## Authenticated Session

Represents a verified learner/workspace identity with the existing sign-in, expiration, and sign-out lifecycle.

| Field | Meaning | Validation / rules |
|---|---|---|
| `identity` | Verified Google subject (or Development identity) | Required; established by authentication, never supplied by a count claim |
| `workspaceId` | TypingNeko learner/workspace identifier | Required; must match the authenticated identity's workspace |
| `expiresAt` | Existing fixed session expiry | Existing 30-day lifetime remains unchanged |
| `roomCounts` | Optional versioned map from room/group ID to active vocabulary count | Protected as part of the authenticated ticket; omit/fallback when absent, invalid, or oversized |

## Active-Circuit Count Snapshot

An in-memory view of the ticket count map used by an active Interactive Server circuit to render pages without database count lookups. It is not a new persistent store and does not authorize requests.

| Field | Meaning | Validation / rules |
|---|---|---|
| `roomCounts` | Current circuit's per-room count map | Initialized from the authenticated ticket; changed only from successful authenticated mutation responses or authoritative fallback reads |
| `workspaceId` | Workspace the snapshot belongs to | Must match the circuit's authenticated workspace; discard on account/workspace change |

## Per-Room Active Vocabulary Count

A summary snapshot for one learner-owned Hypothesis room.

| Field | Meaning | Validation / rules |
|---|---|---|
| `groupId` | Stable room/group identifier and map key | Must be associated with the authenticated workspace; not a room list or display name |
| `activeCount` | Count of vocabulary entries where `IsActive` is true | Non-negative integer; derived from authoritative storage |

### Relationships

- One authenticated session belongs to one verified identity and one workspace.
- One session snapshot may contain zero or more per-room counts.
- The active circuit snapshot is derived from the session snapshot and remains scoped to the same authenticated workspace.
- A room count is scoped by both workspace/learner and group ID; counts are not shared across workspaces or rooms.
- A missing room entry is unknown, not zero; retrieve the authoritative count before displaying it.

### State transitions

- **Ticket issued**: resolve workspace identity, load current active counts, encode map if within the cookie budget, then issue the existing protected ticket.
- **Sync succeeds or returns `empty`**: persisted room vocabulary has been reconciled; recompute counts and refresh the map on the response.
- **Sync fails**: do not update counts based on failed Sync changes; retain the last valid map or fall back to authoritative reads.
- **Entry activation/deactivation succeeds**: recompute and refresh counts on the response. A failed operation does not change cached counts.
- **Mutation response received by active circuit**: apply the successful response count to the in-memory snapshot so the current UI updates without a full reload.
- **Cache absent, malformed, wrong version, or too large**: treat affected counts as unavailable and use learner-and-room-scoped authoritative reads; do not treat as authorization.
- **Sign-out or expiry**: the existing authentication lifecycle ends access and invalidates the usable ticket.

### Size and serialization

- Use one compact, versioned count-map claim rather than one claim per room.
- Keep the payload to identifiers and integers; exclude names, individual words, tags, credentials, and annotation data.
- Enforce a measured total protected-cookie size budget. Omit the cache map rather than truncate values or fail sign-in if it cannot fit.
