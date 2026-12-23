# Data Model: Practice Input Focus

This feature introduces no persisted entities, database changes, or domain-level state. The following transient UI state describes the focus lifecycle needed to implement and verify the specification.

## Practice Session View

Represents the currently rendered practice experience.

| Field | Type | Description | Validation / lifecycle |
|---|---|---|---|
| Session identifier | Guid | Identifies the active practice session | Must correspond to the mounted client session before typing can be enabled |
| Session status | Loading, Active, Empty, Complete | Current state of the practice view | Only Active exposes a typing target ready for input |
| Practice words | Ordered list of practice words | Words included in the session | An active target requires a non-empty list |
| Current word index | Integer | Current word for normal practice | Valid only in Active state and within the word list |
| Entry path | Room or Daily | Existing route/session source | Does not change typing rules; both paths initialize focus consistently |

## Typing Target Focus

Transient browser focus and listener readiness for the current practice session.

| Field | Type | Description | Validation / lifecycle |
|---|---|---|---|
| Target availability | Boolean | Whether an active word is rendered and can accept input | True only for an initialized, non-empty Active session |
| Keyboard handler attached | Boolean | Whether the session keydown handler is installed on the typing area | Must be true before initial focus is directed to the target |
| Focus owner | Typing target, other practice control, outside practice | Current browser focus destination | Word transitions preserve deliberate focus outside the target; ordinary typing continues while focus remains on target |
| Focus request | Pending or None | One-time request associated with session initialization | Consume after the active target and handler are ready; do not apply to empty or complete states |

## State Transitions

| From | Event | To | Focus behavior |
|---|---|---|---|
| Loading | Active non-empty session and handler initialized | Active | Focus typing target for initial readiness |
| Active | Correct word advanced to next word | Active | Keep typing ready if it still owns focus; do not steal focus from another control |
| Active | Learner moves focus to word trace/control | Active | Preserve the learner's selected focus |
| Active | No eligible words | Empty | No typing target focus |
| Active | Final word completed | Complete | Keep existing result-screen focus behavior; no typing-target focus |
| Active | Session restart | Loading then Active | Initialize new session and focus its active typing target |

## Relationships and Constraints

- A Practice Session View has zero or one active Typing Target Focus state.
- The focus state belongs to the currently mounted session; it must not leak across session identifiers or stale DOM elements.
- No changes are made to existing practice word selection, attempt persistence, scoring, or completion entities.