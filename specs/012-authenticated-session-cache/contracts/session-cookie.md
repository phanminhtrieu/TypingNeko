# Session Cookie Contract: Per-Room Active Vocabulary Counts

## Scope

The existing authenticated cookie ticket may carry a compact snapshot of active vocabulary counts for the authenticated learner's rooms. It does not expose a new anonymous interface or change authentication/authorization semantics.

## Ticket data

- Required existing identity and workspace claims remain the only basis for authenticated access.
- Optional count-map claim: versioned compact map of `groupId → activeCount`.
- Count values are non-negative counts of active vocabulary entries for that learner and room.
- The map excludes room names/lists, tags, vocabulary records, annotation text, credentials, and provider tokens.
- The map is protected by the existing cookie ticket protection, HttpOnly cookie policy, and existing session expiry.
- Invalid, absent, or unsupported-version map data is treated as a cache miss, not as zero and not as authorization.

## Read behavior

- A page may use a valid cached count only for the authenticated workspace and requested room.
- A missing count is read from authoritative storage with learner/workspace and room scope.
- No room membership or vocabulary authorization decision is made from the cached count.
- The active Interactive Server circuit may hold an in-memory copy for rendering; it is initialized from the authenticated ticket and is not an independent persistent or authorization source.

## Refresh behavior

- Initial sign-in populates the map from authoritative active counts when it fits the configured cookie size budget.
- Successful Sync and successful activation/deactivation refresh the count map after persistence completes. An `empty` Sync is successful and refreshes counts; a failed Sync does not refresh from failed changes.
- Mutation responses issue a renewed protected ticket while retaining the existing persistence and expiration settings.
- Mutation responses include the refreshed count/map information needed by the current UI circuit to update its in-memory room summary without a full reload.
- If the count map exceeds the measured cookie budget, omit the map and use authenticated authoritative count reads. Never truncate the map or fail sign-in.

## Existing application HTTP flows affected

- `GET /api/hypothesis/rooms`: retains its existing room-list semantics; returned counts remain active counts. A valid ticket count may supply the count projection without repeating the aggregate count query.
- `POST /api/hypothesis/rooms/{groupId}/sync`: retains success/empty versus failed status semantics; successful results refresh the auth ticket.
- `PATCH /api/vocabulary/{id}`: retains scoped activation/deactivation behavior; successful `isActive` changes refresh the auth ticket.
- Interactive-server UI actions that perform these mutations must use the authenticated HTTP flows so the browser receives updated `Set-Cookie` headers.
- The browser invokes same-origin endpoints with its HttpOnly authentication cookie; do not make a server-to-server request that lacks the browser's authenticated cookie.

No new public endpoint or database schema is introduced by this design.
