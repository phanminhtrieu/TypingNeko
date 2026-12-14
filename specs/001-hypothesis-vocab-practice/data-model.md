# Data Model: Hypothesis Vocabulary Typing Practice

## Learner

| Field | Type | Rules |
|---|---|---|
| Id | UUID | Required; unique |
| DisplayName | string | Required; maximum 100 characters |
| SettingsJson | string | Optional; serialized application preferences |
| CreatedAtUtc | DateTimeOffset | Required |

## HypothesisConnection

| Field | Type | Rules |
|---|---|---|
| LearnerId | UUID | Required; foreign key |
| HypothesisUserId | string | Required when connected |
| IsEnabled | bool | Default true |
| LastSuccessfulSyncUtc | DateTimeOffset? | Updated only after successful sync |
| LastSyncStatus | enum | None, Success, Empty, Partial, Failed |

The Hypothesis API credential is a server secret, not a database entity field.

## HypothesisAnnotation

| Field | Type | Rules |
|---|---|---|
| Id | string | Hypothesis annotation ID; required |
| Uri | string | Source URI; required |
| HighlightText | string | Exact highlighted text; required |
| TagsJson | string | Serialized tags; must contain `vocab` case-insensitively |
| UpdatedAtUtc | DateTimeOffset | Required |
| LastObservedAtUtc | DateTimeOffset | Required |

## VocabularyEntry

| Field | Type | Rules |
|---|---|---|
| Id | UUID | Required; unique |
| LearnerId | UUID | Required |
| DisplayText | string | Readable text shown in practice; 1–500 characters |
| NormalizedText | string | Case-insensitive Unicode normalized deduplication key |
| IsActive | bool | Default true |
| IsPhraseConfirmed | bool | Default false until a phrase is accepted |
| RemovedAtUtc | DateTimeOffset? | Retains historical references after removal |
| FirstImportedAtUtc | DateTimeOffset | Required |

### Relationships

- A Learner has many HypothesisAnnotation records and VocabularyEntry records.
- A VocabularyEntry may derive from one or more HypothesisAnnotation records.
- Removing or disabling a VocabularyEntry does not remove historical PracticeAttempt records.

## PracticeSession

| Field | Type | Rules |
|---|---|---|
| Id | UUID | Required |
| LearnerId | UUID | Required |
| StartedAtUtc | DateTimeOffset | Required |
| CompletedAtUtc | DateTimeOffset? | Set after the session finishes |
| Status | enum | Active, Completed, Abandoned |
| WordsAttempted | int | Derived from attempts |
| WordsCompleted | int | Derived from successfully completed entries |
| AccuracyPercent | decimal | 0–100 |
| ElapsedMilliseconds | long | Non-negative |

## PracticeAttempt

| Field | Type | Rules |
|---|---|---|
| Id | UUID | Required |
| SessionId | UUID | Required |
| VocabularyEntryId | UUID | Required even if entry is later removed |
| DisplayTextSnapshot | string | Preserves the text used for the attempt |
| TypedText | string | Learner response |
| AccuracyPercent | decimal | 0–100 |
| ErrorCount | int | Count of differing character positions |
| AttemptNumber | int | Retried attempts begin at 1 |
| Completed | bool | True only after an exact successful response |
| StartedAtUtc | DateTimeOffset | Required |
| CompletedAtUtc | DateTimeOffset? | Required when completed |

## State Transitions

- **VocabularyEntry**: Active → Inactive/Removed. Historical attempts remain linked.
- **PracticeSession**: Active → Completed or Abandoned.
- **PracticeAttempt**: Pending → Incorrect or Completed. Incorrect attempts may be retried.
- **HypothesisConnection**: None → Connected → SyncSuccess/Empty/Partial/Failed.

## Validation Rules

- `vocab` is matched case-insensitively.
- `NormalizedText` must not be blank and must produce at most one active entry per learner.
- A session cannot start without at least one active vocabulary entry.
- A PracticeSession elapsed time cannot decrease after completion.
- Character-level feedback compares against `DisplayTextSnapshot` rather than live vocabulary data.
