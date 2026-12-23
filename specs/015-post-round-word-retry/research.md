# Research: Post-Round Word Retry

## Current application behavior

- **Decision**: Implement the retry decision and optional follow-up pass as transient state within the existing browser typing session; retain the same server-side `PracticeSession` throughout both passes.
- **Rationale**: The selected word order and active input state are currently held by `TypingTest.razor.js`, while the database persists attempts and the existing service completes the session once. The specification scopes retry choices to one active session and explicitly discards them at restart/abandonment/completion. Creating a second persisted session would split the completion summary and daily assignment lifecycle.
- **Alternatives considered**: Persist retry choices and rounds in the database; create a second practice session for the follow-up. Both add durable state and complicate regular and Daily Practice completion without a user requirement to recover choices after leaving/reloading.

## Completion and context integration

- **Decision**: Add the choice to the existing successful-word context pause. Keep context loading and fallback behavior intact, and do not advance or call session completion until that word's choice is confirmed.
- **Rationale**: The client currently serializes attempt persistence and context resolution, then advances on Space/Enter. Keeping the decision within this pause preserves context ownership and provides a single guarded transition point. The left/right arrows are reserved for Retry/Not retry only while that decision is active; Space/Enter must not bypass the required decision confirmation.
- **Alternatives considered**: Add a separate page/dialog after context; that interrupts the current flow and is not required by the spec. Allow Space/Enter to continue before a choice; that violates the requirement to record a decision per initially completed word.

## Retry round sequencing

- **Decision**: Maintain an ordered list of original session word indexes confirmed for retry. After every initial-round word is decided, switch the client to one follow-up pass over those words; when that pass ends, complete the original session. Never offer retry decisions during the follow-up pass.
- **Rationale**: Index references preserve the original word identity, snapshot text, context cache, comments, and word order while avoiding duplicate vocabulary objects. A round cursor can address the target index without mutating the original session roster used by the trace and summary.
- **Alternatives considered**: Append copied words to the initial roster (risks duplicate IDs and mismatched server targets); launch another session (splits progress and daily completion); permit retry-of-retry (unbounded and out of scope).

- **Decision**: Keep post-round pass state distinct from the existing trace-row retry state.
- **Rationale**: `TypingTest.razor.js` already has `retryMode` for temporarily retrying a submitted trace row and resuming an interrupted current word. Reusing that flag would conflate two different flows and risk breaking the existing trace behavior. The follow-up pass gets its own round-kind and cursor state; the trace continues to identify the active original word index.
- **Alternatives considered**: Reuse the current `retryMode`/`retryIndex` fields; rejected because that state is designed for one temporary detour, not a full ordered round.

- **Decision**: During the follow-up pass, keep the trace tied to the original roster, mark the active retry target as current, preserve other completed states, and identify the follow-up round in the progress label.
- **Rationale**: This preserves trace order and original word identity while making progress intelligible when the retry list is only a subset of the initial round.
- **Alternatives considered**: Replace the trace with a shortened/reordered copy; rejected because it obscures relationship to initial progress and may invalidate trace indexes.

## Persistence and metrics

- **Decision**: Persist each successful retry attempt through the existing `RecordAttemptFromClientAsync` path and only call `CompleteSessionFromClientAsync` after the follow-up pass, if any, is done. Preserve existing summary calculations, including their treatment of all recorded attempts.
- **Rationale**: The application already records attempts and aggregates summary accuracy across attempt rows; session elapsed time spans from session start to completion. The feature specification requires preserving existing summary rules and daily completion behavior, so retries use the same path instead of introducing a parallel metric model. Daily completion continues to count distinct assigned words and occurs only at the end of the optional retry pass.
- **Alternatives considered**: Ignore retry attempts for accuracy/time or change daily completion counts. These alter existing score definitions and are not requested.

## Keyboard, pointer, and visual behavior

- **Decision**: Default the open decision to Not retry. An arrow matching the current selection confirms it; an arrow for the opposite option changes selection. Space also confirms the current selection. Provide option cards plus one centered visible confirmation action for pointer/touch.
- **Rationale**: A learner who understood the word can continue by pressing Right Arrow once; a learner who selects Retry must make a separate confirmation press. Space remains a consistent confirm action, and a single centered visible confirmation avoids duplicated controls shifting to separate columns.
- **Alternatives considered**: Arrow keys only selecting and requiring Space for every keyboard confirmation; keeping separate confirm buttons under each option; requiring keyboard for all users (excludes pointer/touch users); carrying the reference's palette unchanged (conflicts with the request to match the application design).

## Validation approach

- **Decision**: Test the session state/round transition logic as a dependency-free JavaScript unit in Node, assert rendered choice accessibility through the existing bUnit app test project, and extend application tests for repeated successful attempts and Daily Practice completion summaries. Run focused Node tests and relevant .NET tests, then the full solution suite.
- **Rationale**: The keyboard and round-state lifecycle lives in a browser module; service tests alone cannot prove its transitions. The repository has an existing Node test precedent and bUnit coverage for accessible word-trace markup.
- **Alternatives considered**: Rely only on manual browser checks (not repeatable); add a browser automation dependency solely for this feature (unnecessary when the state model can be independently tested and controls rendered with bUnit).
