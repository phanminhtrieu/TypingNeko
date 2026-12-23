# Data Model: Post-Round Word Retry

## Scope

Retry selection and round state are transient client-side state for one active practice session. This feature introduces no persisted entity, database column, migration, or public API contract.

## Practice Session (existing)

| Field / state | Type | Rules in this feature |
|---|---|---|
| Session identifier | UUID | Remains the same for the initial and optional follow-up round. |
| Original ordered words | Ordered list of existing vocabulary/session word snapshots | Remains the authoritative roster; each word is identified by its original index and existing word ID. |
| Persisted attempts | Existing attempt records | Initial-round and follow-up-round correct submissions use the same session and target word identity. Existing attempt aggregation remains unchanged. |
| Completion status | Existing active/completed status | The server session remains active until all required rounds finish; completion is recorded once at the end. |

## Retry round state (transient)

| Field | Type | Validation / behavior |
|---|---|---|
| Round kind | `initial` or `retry` | Starts as `initial`; transitions at most once to `retry`. |
| Initial round cursor | Non-negative integer | Identifies the current position in the original ordered roster. |
| Decision visibility | Boolean | False during the initial context review; becomes true only after the learner presses Space to open the decision overlay. |
| Selected decision | `retry` or `not-retry` | Defaults to `not-retry` while the centered decision overlay is open; arrows and card clicks may change it before confirmation. |
| Confirmed retry indexes | Ordered unique list of original word indexes | Add an index only after Retry confirmation. Its order matches the original practice order, regardless of when decisions were made. Not retry adds no index. |
| Retry round cursor | Non-negative integer | Identifies the current position in the confirmed retry-index list. |
| Decision transition guard | Boolean / transient state | Prevents a repeated keyboard or pointer event from committing or advancing the same decision more than once. |
| Round metrics | Existing client typing counters | Continue accumulating under the existing session metrics behavior across both rounds. |

## State transitions

1. `initial.typing` → `initial.context-loading` / `initial.context-visible` after a correct submission, with the successful attempt recorded once.
2. Initial-round context pause → `decision-unselected`; ArrowLeft/ArrowRight or a choice card selects a value without advancing.
3. Repeating the selected arrow confirms that selection; a separate visible confirmation action confirms the currently selected pointer/touch choice.
4. Confirmed Retry appends the current original word index once; confirmed Not retry does not modify the retry list. Then either advance the initial cursor or finish the initial round.
5. Initial round completion → `retry.typing` at cursor zero if the retry list is non-empty; otherwise → session completion.
6. Retry-round context pause → continuation without a second Retry/Not retry choice. Advance until retry indexes are exhausted, then → session completion.
7. Restart, abandonment, or completion disposes the client state. No retry state is restored after reload.

## Existing entities affected

- **PracticeAttempt**: Existing completed-attempt data remains unchanged structurally. A retry submission creates another successful attempt for the same vocabulary target and session.
- **DailyPracticeAssignment** and **DailyPracticeAssignmentWord**: No changes. The same assignment and session are used through the retry pass; daily completion is deferred until the end.
