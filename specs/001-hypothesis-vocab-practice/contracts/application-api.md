# Application API Contract

The MVP uses Blazor Server component calls and server-side services. These HTTP contracts describe external integration boundaries and can be implemented as minimal API endpoints if a separate client is needed later.

## POST `/api/hypothesis/sync`

Syncs tagged annotations for the current learner.

**Success 200**

```json
{
  "status": "success",
  "importedCount": 42,
  "createdCount": 5,
  "deduplicatedCount": 2,
  "removedCount": 1
}
```

**Empty 200**

```json
{
  "status": "empty",
  "importedCount": 0,
  "createdCount": 0,
  "deduplicatedCount": 0,
  "removedCount": 0
}
```

**Failure 502**

```json
{
  "status": "failed",
  "message": "Hypothesis could not be reached. The last successful import remains available.",
  "lastSuccessfulSyncUtc": "2026-12-14T10:30:00Z"
}
```

## GET `/api/vocabulary?query=&activeOnly=true`

**Success 200**

```json
{
  "items": [
    {
      "id": "uuid",
      "displayText": "resilience",
      "isActive": true,
      "sourceUri": "https://example.com/article",
      "sourceAnnotationId": "annotation-id",
      "isPhraseConfirmed": true
    }
  ]
}
```

## PATCH `/api/vocabulary/{id}`

Updates active state or confirms a phrase.

```json
{
  "isActive": false,
  "isPhraseConfirmed": true
}
```

**Success 204**

## POST `/api/sessions`

Starts a practice session.

```json
{
  "vocabularyEntryIds": ["uuid-1", "uuid-2"]
}
```

**Success 201**

```json
{
  "sessionId": "uuid",
  "entryIds": ["uuid-1", "uuid-2"]
}
```

**Validation 422** when no active entries are supplied.

## POST `/api/sessions/{sessionId}/attempts`

Submits one learner response.

```json
{
  "vocabularyEntryId": "uuid-1",
  "typedText": "reselience",
  "startedAtUtc": "2026-12-14T10:31:00Z"
}
```

**Success 200**

```json
{
  "completed": false,
  "accuracyPercent": 88.9,
  "errorPositions": [3],
  "attemptNumber": 1,
  "canRetry": true
}
```

## POST `/api/sessions/{sessionId}/complete`

Completes and validates a session.

**Success 200**

```json
{
  "status": "completed",
  "wordsAttempted": 10,
  "wordsCompleted": 9,
  "accuracyPercent": 94.5,
  "elapsedMilliseconds": 125000
}
```

## GET `/api/progress`

Returns session history and per-vocabulary summary.

**Success 200**

```json
{
  "sessions": [],
  "vocabularyProgress": []
}
```
