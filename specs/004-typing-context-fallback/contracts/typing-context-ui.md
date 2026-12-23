# Internal Contract: Typing Context UI

This feature adds an internal Application-to-Blazor/JavaScript interaction. It does not expose a new public HTTP endpoint.

## Practice context result

For an authenticated learner, active practice session, selected room, and vocabulary entry, resolve a result shaped conceptually as:

- `status`: `available`, `unavailable`, or `loading` (loading is a browser UI state, not a persisted outcome).
- `contexts`: zero or more `{ annotationId, sentence, matchStart, matchLength, sourceUri }` records.
- `message`: optional user-readable unavailable explanation; must not expose internal fetch/DNS/parser diagnostics.

The Application service must verify the session, learner, room, and entry ownership before returning context. Do not rely on browser-supplied learner identifiers. The context collection only includes annotations associated with that vocabulary item in the same room and learner scope.

## Keyboard interaction

| Current state | Input | Result |
|---|---|---|
| Typing an incomplete phrase | Space matching the next expected phrase character | Type that space; remain in Typing. |
| Typing, text incomplete or incorrect | Space or Enter | Keep existing error feedback; do not reveal or advance. |
| Exact text complete | First Space or Enter | Preserve green completion, enter LoadingContext or ContextVisible from cache, request contexts once, and do not advance. |
| LoadingContext | Space or Enter / key repeat | Do not advance or start duplicate retrieval. |
| ContextVisible with contexts | Click a linked box | Open that card's source URI externally; keep the practice item and result unchanged. |
| ContextVisible with contexts or unavailable status | Next Space or Enter | Advance once, or complete the session if this was the final item. |

## Rendering and navigation guarantees

- Treat sentence, message, and source URI as untrusted data.
- Render sentence as text and highlight only the supplied match range using a semantic inline element; never inject page HTML.
- A card is clickable only for a parsed absolute HTTP(S) URI with no user-info and an allowed port. Open with `noopener`/`noreferrer` protection.
- Keep cards independently associated with their own annotation/source.
- Identical normalized sentence text appears once per vocabulary item, with deterministic source selection as specified in [data-model.md](../data-model.md).
- Context retrieval errors, blocked destinations, ambiguous quotes, and unsupported pages map to a generic unavailable state; do not expose internal network details or fail the active practice session.
- Loading and unavailable states must be perceivable without relying on color alone and must not steal typing focus from the practice input.
