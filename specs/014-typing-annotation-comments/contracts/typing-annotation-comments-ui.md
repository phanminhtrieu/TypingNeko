# Internal Contract: Typing Annotation Comment Overlay

This feature adds no public HTTP endpoint. It extends the existing internal Blazor-to-JavaScript practice-session payload used by the typing page.

## Practice-word payload

Each word supplied to the active session contains:

- `id`: existing vocabulary entry ID, or daily assignment-word ID.
- `text`: existing word or phrase to type.
- `comments`: an array of distinct non-empty plain-text annotation bodies. The server filters by active learner, room, practice-item relationship, and connected Hypothesis user identity before sending them. Empty arrays are valid.

Only words in the current bounded practice session are sent. The browser does not provide learner IDs or author identity as trusted input.

## Display and keyboard behavior

| Current state | Event | Result |
|---|---|---|
| Typing an incomplete or incorrect target | Character input | Keep overlay hidden; preserve typing feedback. |
| Typing target | Input becomes an exact match for the complete word/phrase | Show the item’s comments immediately in a floating overlay; do not submit or advance. If there are no comments, keep it hidden. |
| Exact target complete | Space or Enter | Preserve existing submit/context behavior; no extra comment-specific keypress or delay. |
| Context visible / next target | Existing Space or Enter progression | Advance as before and clear the previous item’s overlay. |
| Submitted-word retry | Exact target match during retry | Show the same comments for the retried item; preserve retry return behavior. |
| Restart or new session | Session replacement | Clear overlay and all prior session comments. |

## Rendering and accessibility guarantees

- Overlay positioning is removed from normal document flow and MUST NOT shift the typing target, toolbar, trace, or footer.
- At supported viewport sizes the overlay stays within the viewport, offers internal scrolling for overflow, and does not obstruct the typing target or progression controls. The mobile word trace remains usable.
- Render every comment as literal text using safe DOM text APIs; do not interpret HTML or Markdown.
- Announce newly visible comments through a polite live region without moving focus from the typing surface or intercepting Space, Enter, Tab, or Escape.
- On target change, retry transition, restart, or session disposal, clear stale content so comments cannot be mistaken for the next word.

## Data refresh

Comments are loaded from the local synchronized annotation store during session initialization. A missing, stale, or unsynced comment produces an empty array; a Hypothesis network request is never made as a consequence of typing or completing a word. New/changed comments become available on the next successful room sync and practice-session initialization.
