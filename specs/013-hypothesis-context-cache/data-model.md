# Data Model: Hypothesis Context Cache

**Feature**: `013-hypothesis-context-cache`

This feature reuses the existing annotation context fields. It does not add a new entity or require a database migration.

## Existing Entity: HypothesisAnnotation

Represents a Hypothesis annotation imported for one learner and room, including the cached source context associated with that annotation.

| Field | Role in this feature | Validation / behavior |
|---|---|---|
| `Id` | Stable identity of the source annotation and cached context | Existing Hypothesis annotation ID primary key; retained as source identity |
| `LearnerId` | Workspace ownership boundary | All reads and writes must be scoped to authenticated learner |
| `GroupId` | Room boundary | Context returned only within the selected room/session |
| `Uri` | Original source page | Revalidated by existing source URI policy before fetching or linking |
| `HighlightText` | Annotation quote to locate and highlight | Existing non-empty vocabulary eligibility and matching rules apply |
| `SelectorPrefix`, `SelectorSuffix` | Source quote selectors and excerpt fallback | Existing input bounds are retained |
| `ContextStatus` | Cache state: unavailable or available | `Available` requires sentence and valid positive match range; `Unavailable` with usable quote selectors is a durable excerpt fallback, otherwise it may be retried after the negative-cache interval |
| `ContextSentence` | Persisted extracted source sentence | Maximum 2,000 characters; may be absent when unavailable |
| `ContextMatchStart`, `ContextMatchLength` | Range of the quote within the sentence | Start is non-negative, length is positive, and range ends within sentence length |
| `ContextFetchedAtUtc` | Last attempt timestamp | Used for retrying unavailable results; available results do not expire solely due to age |

## Relationships and Scope

- One `HypothesisAnnotation` owns zero or one persisted context result at a time.
- A vocabulary item may resolve to multiple annotations; each annotation retains its own context and source URI.
- Context aggregation remains per vocabulary target and selected room. Existing ordering and normalized-sentence deduplication are preserved.
- `LearnerId` and `GroupId` remain the isolation scope; context selection must follow the active practice session and its authenticated learner.
- At practice-session readiness, a per-client session map may hold the requested items' reusable context results. It is transient, scoped to the active session, and discarded when that session is disposed; the database remains the source of truth.

## State and Transitions

| Current state | Event | Next state | Persistence behavior |
|---|---|---|---|
| No context | First context request; source fetch succeeds | Available | Save sentence, match range, and timestamp |
| No context | First context request; source fetch fails or quote cannot be located | Unavailable | Save retry status/timestamp; return a recoverable unavailable result and a selector-derived excerpt if valid selectors exist |
| Available | Repeat context request, regardless of cache age | Available | Return saved data without Hypothesis or source-page access |
| Available | Successful room sync changes URI, highlight, or quote selectors | No context / refresh needed | Existing sync invalidation clears only the changed annotation's cached fields; fetch lazily on the next context request |
| Any state | Room sync fails or is incomplete | Same as before sync | Do not invalidate or replace saved context |
| Unavailable with usable selectors | Any repeat request until source metadata changes | Unavailable | Build and return the selector-derived excerpt from persisted prefix/highlight/suffix without another source-page request |
| Unavailable without usable selectors | Retry interval elapses and next request fetch succeeds | Available | Replace unavailable state with valid sentence/range |
| Unavailable without usable selectors | Retry interval elapses and next request fetch fails | Unavailable | Update attempt timestamp; do not present partial context |

## Practice Readiness State

| State | Event | Next state | Behavior |
|---|---|---|---|
| Loading saved context | Database preload is in progress | Ready | Do not accept typing input yet; retain the normal practice UI and provide a loading/readiness indicator |
| Loading saved context | Preload completes with saved full contexts or selector excerpts | Ready | Populate the active session's transient context map, then enable typing |
| Loading saved context | Preload completes with no saved context or fails | Ready | Enable typing; only context requests with no reusable saved result use the existing retrieval flow after the word is completed |
| Ready | Learner correctly completes a word with a preloaded context | Ready | Render the context synchronously from the in-memory session map |

## Persistence and Migration

The EF model already maps these fields in `TypingNekoDbContext`; both SQLite and PostgreSQL migration histories already contain them. No new columns, table, index, or migration is planned. The implementation should confirm model snapshot and migration tests still pass after changing cache policy behavior.
