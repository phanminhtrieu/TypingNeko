# Data Model: Typing Context Fallback

## Existing Entity: HypothesisAnnotation

The existing annotation row is scoped by `LearnerId` and `GroupId`, identified by the Hypothesis annotation `Id`, and stores the source `Uri` and exact highlighted text. Extend it to cache the optional source sentence and quote-selector metadata.

| Field | Type / shape | Rules |
|---|---|---|
| `Id` | string | Existing Hypothesis annotation identifier; stable annotation identity. |
| `LearnerId` | Guid | Existing owner scope; every context query must constrain this value. |
| `GroupId` | string | Existing room scope; every context query must constrain this value. |
| `Uri` | string | Existing source page URI; untrusted input and validated before navigation or retrieval. |
| `HighlightText` | string | Existing `TextQuoteSelector.exact` value (or existing fallback mapping); preserved as the quote to locate and highlight. |
| `SelectorPrefix` | nullable string | Optional Hypothesis quote context used only to disambiguate a repeated quote. |
| `SelectorSuffix` | nullable string | Optional Hypothesis quote context used only to disambiguate a repeated quote. |
| `ContextStatus` | enum/string | `NotRequested`, `Available`, or `Unavailable`; a null/missing legacy value is treated as `NotRequested`. |
| `ContextSentence` | nullable string | Plain-text sentence only; bounded to 2,000 characters; never contains source HTML. Required when status is `Available`. |
| `ContextMatchStart` | nullable integer | Zero-based UTF-16 offset into `ContextSentence` for the located exact quote. Required when status is `Available`. |
| `ContextMatchLength` | nullable integer | Length of the located exact quote in the stored sentence. Required when status is `Available`; positive and within sentence bounds. |
| `ContextFetchedAtUtc` | nullable DateTimeOffset | Last extraction attempt timestamp. Required for cached `Available` and `Unavailable` outcomes. |
| `UpdatedAtUtc`, `LastObservedAtUtc`, `TagsJson` | existing | Retain existing sync and tag behavior. |

### Cache lifecycle

- If URI, exact quote, prefix, or suffix changes during Hypothesis sync, clear context sentence, match range, status, and timestamp to `NotRequested`.
- An `Available` result is reusable for up to 7 days; after expiry it can be refreshed on reveal.
- An `Unavailable` result is reusable for 15 minutes; after expiry it can be retried, allowing transient source failures to recover.
- Source retrieval failure never changes the annotation's URI/highlight, vocabulary eligibility, active state, room sync status, or practice outcome.
- New columns are nullable/default-safe for existing rows; SQLite and PostgreSQL migration paths must both be updated.

## Derived Entity: FallbackContext

A context box is projected from an annotation only when it has a safe source URI and an available sentence. It is not a separate persisted entity.

| Field | Type / shape | Rules |
|---|---|---|
| `AnnotationId` | string | Identifies the source annotation and determines the correct source link. |
| `Sentence` | string | Plain text, at most 2,000 characters. |
| `MatchStart` | integer | Zero-based start offset of the exact quote. |
| `MatchLength` | integer | Length of the highlighted quote. |
| `SourceUri` | nullable absolute URI | Included only when it is a valid HTTP(S) URI without user-info and on port 80 (HTTP) or 443 (HTTPS); otherwise the card is non-clickable. |

Contexts are associated with one vocabulary entry by normalized `HighlightText` within the same learner and room. Sentence deduplication uses Unicode Form C, trims leading/trailing whitespace, collapses each internal whitespace run to one ASCII space, and compares invariant case-insensitively; punctuation remains significant and the first displayed sentence text is preserved. Order sources by canonical absolute URI (lowercase scheme/host, normalized default port, remaining URI components compared ordinally), then annotation ID ordinally. If duplicate sentences have different sources, keep the first safe source by that stable ordering.

## Existing Entity: PracticeSession / PracticeAttempt

No persistence schema change is required for attempt or session records. One exact successful typing action remains one completed attempt. Revealing context, waiting for retrieval, or opening a source does not create an attempt or change accuracy. The existing session wall-clock elapsed duration continues to include time spent reviewing context and advancing.

## State Model: Browser Practice Item

1. `Typing`: input characters and phrase-internal spaces; incorrect/incomplete submit retains existing feedback.
2. `CorrectAwaitingReveal`: exact text is complete and the current green feedback is retained; first Space or Enter requests/reveals context.
3. `LoadingContext`: at most one lookup for this item is active; repeated keys do not advance or duplicate requests.
4. `ContextVisible`: show all distinct available boxes, or a clear unavailable message; next Space or Enter advances.
5. `NextItem` or `SessionComplete`: progress once; the final item completes the existing session once.

Spaces that belong to an expected phrase are consumed in `Typing` and cannot trigger the reveal transition. Space and Enter are interchangeable only after exact completion.
