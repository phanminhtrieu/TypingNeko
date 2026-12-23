# Research: Typing Annotation Comments

## Decision 1: Persist Hypothesis annotation body separately from the highlight

- **Decision**: Capture Hypothesis's annotation `text` body as `CommentText`, separately from the selected text quote used for `HighlightText`. Persist the author identifier from the Hypothesis response as `AuthorId`. Keep current highlight selection unchanged (`target.selector[].exact` preferred, existing `text` fallback retained for selector-less annotations).
- **Rationale**: The current response maps `text` only as a last-resort highlight and `HypothesisAnnotation` does not persist the annotation body or author. The requested note is the direct annotation body, distinct from source-page context and from replies. Keeping the body separate avoids confusing an exact quote with the user’s note. Hypothesis rooms may contain other members’ annotations, so author identity lets the comment feature honor the learner-authored requirement without changing which annotations are eligible vocabulary.
- **Alternatives considered**:
  - Reuse `HighlightText` or source `ContextSentence`: semantically incorrect and would display the quoted passage rather than the annotation comment.
  - Fetch comments from Hypothesis at completion: adds network latency and makes practice depend on an external service; persisted annotation data is already synchronized locally.
  - Filter the entire vocabulary import to the current author: changes existing room-sync behavior and is outside this feature’s scope.

## Decision 2: Scope comments to the exact practice-item annotation relationship

- **Decision**: For ordinary room practice, associate comments with the learner- and room-scoped annotations whose normalized highlight matches the vocabulary entry, consistent with the existing context association. For daily practice, associate comments only with the exact source annotation ID stored on the daily assignment word. In both paths, return only comments whose stored author ID matches the connected Hypothesis user ID; missing author IDs do not qualify. Deduplicate identical comments deterministically after trimming outer whitespace and Unicode Form C normalization, preserving case and line breaks.
- **Rationale**: Vocabulary text can be deduplicated across multiple annotations in ordinary practice, while daily assignments deliberately retain a specific source annotation. This follows the existing context service’s relationship rules and avoids leaking unrelated comments across learners or rooms. Stable ordering and deduplication make multi-annotation display predictable.
- **Alternatives considered**:
  - Use only the first annotation associated with a vocabulary entry: loses other comments for ordinary practice.
  - Match daily words by text: could show comments from another occurrence rather than the assignment’s source annotation.
  - Include all room members’ comments: conflicts with the feature’s learner-authored assumption and may reveal another member’s private note.

## Decision 3: Deliver comments with the practice session payload

- **Decision**: Load comments for the selected practice words from the local database before initializing the browser typing session, then include a `comments` string array on each client practice-word payload. Do not make a Hypothesis request or a completion-time service call.
- **Rationale**: `TypingTest` already creates a bounded session payload for the JavaScript typing module, and session sizes are capped at 100 words. Preloading makes the comment appear at the exact matching keystroke without network or interop latency. It limits transferred comment data to the session rather than the learner’s full vocabulary.
- **Alternatives considered**:
  - Fetch on successful completion: adds a round trip, more state and failure handling, and risks delaying display.
  - Embed comments in vocabulary records for all pages: exposes unnecessary data and broadens the DTO/API surface.

## Decision 4: Display the overlay on exact text completion without changing submission controls

- **Decision**: When client input first matches the entire expected word or phrase, reveal the annotation comment overlay immediately. Keep the existing Space/Enter submission and context/advance state machine unchanged. Clear the overlay when progression, retry, or restart moves to a different typing target.
- **Rationale**: The clarification requires display before Space or Enter. In the current client, those keys submit a complete word; therefore the exact-match keystroke is the earliest point that satisfies the requested timing while preserving existing submission and scoring behavior.
- **Alternatives considered**:
  - Show at `submitCurrentWord()`: that runs only after Space/Enter and violates the clarified timing.
  - Auto-submit on the final character: would replace the established Space/Enter interaction and change session behavior.

## Decision 5: Use a non-layout overlay and plain-text rendering

- **Decision**: Render an overlay outside normal flow, bounded to the viewport with internal scrolling for long/multiple comments. Keep it clear of the word trace and continuation controls at narrow viewports. Insert each comment as text (not HTML/Markdown), provide a polite live announcement, and do not move focus from the typing surface.
- **Rationale**: Absolute/fixed positioning does not change prompt or progress geometry. Plain-text rendering preserves comment content without interpreting untrusted annotation text as markup. Internal scrolling contains long notes without growing the practice layout.
- **Alternatives considered**:
  - Inline cards in the practice grid: can move the prompt and controls, contrary to the specification.
  - Render annotation content as HTML/Markdown: unnecessary and creates an injection risk.

## Persistence and validation

- The application uses .NET 10, ASP.NET Core Razor Components with interactive server rendering, EF Core, SQLite by default, and PostgreSQL when configured. Both providers maintain migration histories.
- Add nullable annotation body and author fields with provider migrations and update both model snapshots. Existing rows migrate as null and therefore show no comment until synchronized again.
- Validate sync create/update/clear behavior, learner/room/author isolation, ordinary and daily association, comment de-duplication, exact-match display timing, no-comments behavior, retry/restart cleanup, responsive overlay rendering, and both migration providers.
- The checked-in constitution file contains template placeholders only; it defines no ratified constraints or gates.
