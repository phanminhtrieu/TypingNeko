# Data Model: Typing Annotation Comments

## Existing entities affected

### HypothesisAnnotation

One imported Hypothesis annotation associated with a learner and room, including a highlighted quote and cached source context.

| Field | Type | Requirement |
|---|---|---|
| `Id` | string | Existing Hypothesis annotation identifier; primary key. |
| `LearnerId` | Guid | Existing owner/workspace scope; required for all lookups. |
| `GroupId` | string | Existing Hypothesis room scope; required for all lookups. |
| `HighlightText` | string | Existing quote text used to associate ordinary vocabulary entries. |
| `CommentText` | nullable string | New nullable raw annotation body from Hypothesis `text`; distinct from `HighlightText` and cached context. |
| `AuthorId` | nullable string | New nullable Hypothesis author identifier from the annotation response; used to restrict displayed comments to the connected learner’s Hypothesis identity. |

`CommentText` and `AuthorId` are refreshed on successful synchronization, including clearing values when the source response has no corresponding value. Existing annotations migrate with both new fields null. Reply/thread records are not loaded or displayed.

### PracticeItem (session word)

Transient word in the current client-side practice session. No new persisted practice-history fields are required.

| Field | Type | Requirement |
|---|---|---|
| `Id` | Guid | Existing vocabulary entry ID, or daily assignment-word ID. |
| `Text` | string | Existing word/phrase target. |
| `Comments` | string array | New session-only list of distinct, non-empty comments already filtered to the authenticated learner identity and item relationship. Empty when none qualify. |

The array is loaded before JavaScript practice initialization and limited to the session’s selected words (at most the existing 100-word session size).

### FloatingCommentPresentation

Transient UI state derived from the active practice item; it is not persisted.

| Attribute | Type | Requirement |
|---|---|---|
| `Visible` | boolean | True when the current typed input exactly matches the full practice target; false before exact completion and after target changes. |
| `Comments` | string array | The active practice item’s preloaded, distinct comments. |
| `ScrollPosition` | browser state | Optional transient internal scroll position; not persisted and reset when the presentation changes. |

## Relationships and selection rules

- An annotation belongs to one learner and one Hypothesis room.
- An ordinary vocabulary entry may match multiple annotations in the same learner/room scope by the existing normalized-highlight comparison; all matched annotation comments by the connected Hypothesis user are candidates.
- A daily assignment word refers to one exact `SourceAnnotationId`; only that annotation’s comment is eligible.
- An annotation is eligible for display only when `AuthorId` equals the learner’s stored connected `HypothesisUserId`, both identifiers are present, and `CommentText` has non-whitespace content.
- Comments are deduplicated after trimming outer whitespace and Unicode Form C normalization using ordinal case-sensitive comparison. Preserve displayed line breaks, punctuation, and case; keep first occurrence by deterministic annotation URI then ID order.

## Lifecycle and state transitions

1. **Sync**: Map annotation `text` to `CommentText` and its source user identifier to `AuthorId`; update or clear both values on subsequent successful syncs.
2. **Session initialization**: Resolve comments for selected ordinary or daily items from persisted annotations, filtered by learner, room, source relationship, and connected Hypothesis identity. Supply only those comments with the browser session words.
3. **Typing**: No overlay is visible while input is incomplete or incorrect.
4. **Exact completion**: When the input first exactly matches the full target, display the comments immediately if the list is non-empty. This does not submit an attempt, advance the item, or alter accuracy.
5. **Existing submission/continuation**: Space or Enter continues to submit and reveal context using the existing state machine. When the target changes, hide and clear the prior item’s presentation. Retrying displays comments again only on exact successful completion.
6. **No comments**: Keep the overlay hidden and preserve the ordinary typing/session flow.

## Validation and integrity rules

- Never query or return annotations outside the active learner and room scope.
- Do not display annotation bodies from other authors or annotations without a usable author identifier.
- Treat null, empty, and whitespace-only comment bodies as absent.
- Treat comment content as untrusted plain text; do not interpret it as HTML or Markdown.
- Do not modify existing vocabulary import eligibility, completion records, or scoring semantics.
