# Hypothesis API Integration Contract

## External endpoints

- API root: `https://hypothes.is/api`
- Search endpoint: `GET https://hypothes.is/api/search`
- Profile endpoint: `GET https://hypothes.is/api/profile`

## Authentication

Send the Hypothesis API token with the `Authorization: Bearer` header from server-side code only.

## Search query

The application should request annotations for the connected learner and include the `vocab` tag. Exact query parameter conventions should be verified in implementation against the installed API documentation.

Example form:

```text
GET /api/search?tag=vocab&limit=200&offset=0
Authorization: Bearer <server-side-token>
```

## Required response fields

```json
{
  "id": "annotation-id",
  "uri": "https://example.com/article",
  "text": "optional learner note",
  "tags": ["vocab"],
  "updated": "2026-12-14T10:00:00Z",
  "target": [
    {
      "selector": [
        {
          "type": "TextQuoteSelector",
          "exact": "resilience"
        }
      ]
    }
  ]
}
```

## Mapping rules

1. Include only annotations whose tag list contains `vocab` case-insensitively.
2. Prefer `target[].selector[].exact` as the highlighted text.
3. Fall back to `text` only when no exact selector exists and the value is explicitly confirmed as a vocabulary entry.
4. Reject blank highlighted text.
5. Normalize whitespace and Unicode for the deduplication key.
6. Preserve punctuation and capitalization in `DisplayText`.
7. Record source URI and annotation ID for traceability.

## Pagination

Use paginated requests until no rows remain or the configured maximum page count is reached. A partial page that retrieves only part of an account's annotations must produce a partial sync status rather than claim full success.

## Error handling

- 401/403: credential or permission failure.
- 429: respect retry timing and surface a temporary sync failure.
- 5xx/network timeout: retry once, then preserve the last successful import.
- Valid empty result: report an empty vocabulary state.
