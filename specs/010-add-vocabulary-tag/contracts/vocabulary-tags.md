# Vocabulary Tag Add Contract

## UI Contract

The Settings page exposes one add-tag form:

- Field: `#new-vocabulary-tag`
- Submit: Enter or the `Add tag` button
- Valid visible input: enables submission and is submitted immediately
- Successful response: tag appears in the list and the field becomes empty
- Failure: existing list remains unchanged and a visible error is shown
- Pending: repeated submit actions are ignored or disabled

## Existing API Contract

### POST `/api/vocabulary-tags`

Adds a tag to the authenticated learner workspace.

**Request body**:

```json
{
  "name": "chess"
}
```

**Success response**:

- Status: `200 OK`
- Body: complete ordered array of configured tag names

**Validation response**:

- Status: `400 Bad Request`
- Body: JSON object containing a human-readable `message`

**Authentication**:

- Requires an authorized learner session.
- The learner identity is derived from the server-authenticated Google identity.

No API contract change is required for this feature.
