# Hypothesis Room Sync Contract

## Hypothesis integration

### `GET https://hypothes.is/api/profile`

Send the configured Hypothesis API token in the server-side `Authorization: Bearer` header. Require a non-null `userid` in the response before considering the credential authenticated. Hypothesis may return a successful anonymous profile with `userid: null`; that is an authentication failure for this integration.

### `GET https://hypothes.is/api/profile/groups`

Send the configured Hypothesis API token in the server-side `Authorization: Bearer` header.

Successful response after profile validation: a JSON array of groups. The application uses `id` as the stable group identifier and `name` for display; `type` and `scoped` may be retained when present. An empty array means no memberships only after the profile was verified as authenticated. A non-success response, malformed payload, or network error is a membership retrieval failure and must not be presented as an empty list.

This endpoint returns groups for which the authenticated user is a member. Do not treat groups returned only by request-context discovery as joined rooms.

### Annotation search for a selected group

Use the existing Hypothesis annotation search operation with exactly one selected `group` filter and the established `vocab` tag filter. Continue pagination until all results are retrieved. Only a complete successful response may reconcile stale entries, and reconciliation is limited to the selected group.

## Application-facing contract

The dashboard calls the same server-side services as the following local application routes. These routes use the app's single configured learner; Hypothesis credentials are never supplied by the browser.

### `GET /api/hypothesis/rooms`

Returns the last-known joined room list plus the latest membership retrieval outcome. A successful response resembles:

```json
{
	"rooms": [
		{
			"groupId": "abc12345",
			"name": "Reading group",
			"groupType": "private",
			"isMember": true,
			"vocabularyCount": 12,
			"syncStatus": "success",
			"lastSuccessfulSyncUtc": "2026-12-15T10:00:00Z",
			"syncMessage": null
		}
	],
	"isAvailable": true,
	"isAuthenticated": true,
	"message": null
}
```

`isAvailable: true` with an empty `rooms` list means membership retrieval succeeded and no joined rooms were found. `isAvailable: false` means retrieval failed; previously known rooms and membership states are retained.

### `POST /api/hypothesis/rooms/{groupId}/sync`

Synchronizes exactly one joined room. A successful response includes that room's result:

```json
{
	"status": "success",
	"importedCount": 12,
	"createdCount": 3,
	"deduplicatedCount": 9,
	"removedCount": 1,
	"message": null,
	"groupId": "abc12345",
	"groupName": "Reading group"
}
```

The status is `success`, `empty`, or `failed`; a failed request returns HTTP 502. There is deliberately no all-rooms sync route.

### List rooms

- Input: current learner and server-configured Hypothesis credential.
- Output: joined rooms with group ID, display name, word count, room sync status, last successful sync time, and membership/sync messages when applicable.
- Failure: distinguish membership retrieval failure from a successfully retrieved empty list. Do not clear the last-known room list on retrieval failure.

### Sync one room

- Input: one explicit Hypothesis group ID selected from the current joined-room list.
- Output: selected group ID and name, status (`success`, `empty`, `partial`, or `failed`), imported/created/deduplicated/removed counts, and a safe explanatory message.
- Behavior: validate current membership, synchronize only that group, update only that room's sync status and vocabulary, and preserve last-successful vocabulary on failure or incomplete paging.
- There is no all-rooms sync operation.

### Room-scoped vocabulary

- `GET /api/vocabulary` requires `learnerId`, `groupId`, and `activeOnly`, with optional `query`.
- `PATCH /api/vocabulary/{id}?groupId={groupId}` updates active state or phrase confirmation only if the entry belongs to that room.
- The entry's group ownership is immutable through update.
- Results and modifications are limited to the specified group.

### Room-scoped practice

- Start input includes one room ID and selected entry IDs.
- Reject empty selection, inactive entries, entries owned by another learner, or entries owned by a different group.
- New session results retain the room ID. Existing session/attempt snapshots remain available.

## User interface behavior

- Dashboard renders one room card per joined room with room name/identity, vocabulary count, last sync state, and a room-specific sync action.
- Syncing state and result are attached to the selected card.
- Dashboard does not provide a bulk-sync action.
- Room-specific vocabulary and practice links carry the selected group context.
- A successful empty membership result, membership retrieval failure, no vocabulary in a selected room, and a room sync failure have distinct messages.