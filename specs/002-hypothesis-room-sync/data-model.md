# Data Model: Hypothesis Room Vocabulary Sync

## HypothesisRoom

| Field | Type | Rules |
|---|---|---|
| GroupId | string | Hypothesis group ID; required; stable primary key within the learner's Hypothesis connection |
| LearnerId | UUID | Required; owning learner |
| Name | string | Display name; may be missing or changed; retain last known value |
| GroupType | string? | Optional Hypothesis group type |
| IsMember | bool | Whether the latest successful membership refresh returned this group |
| LastMembershipCheckUtc | DateTimeOffset? | Updated after successful membership discovery |
| LastSuccessfulSyncUtc | DateTimeOffset? | Updated only after a complete successful room sync, including empty results |
| LastSyncStatus | enum | None, Success, Empty, Partial, Failed |
| LastSyncMessage | string? | Safe user-facing room-scoped detail; never contains credentials |

**Relationships**: A learner has many rooms. A room owns its annotations and vocabulary entries. A room may be marked no longer joined without deleting historical content.

## HypothesisAnnotation

| Field | Type | Rules |
|---|---|---|
| Id | string | Hypothesis annotation ID; required |
| LearnerId | UUID | Required |
| GroupId | string | Required for newly synchronized annotations; references the owning room |
| Uri | string | Source URI; required |
| HighlightText | string | Candidate highlighted text; maximum 500 characters |
| TagsJson | string | Serialized tags; must contain `vocab` case-insensitively for imported vocabulary |
| UpdatedAtUtc | DateTimeOffset | Required |
| LastObservedAtUtc | DateTimeOffset | Required |

**Key**: Annotation ID remains globally unique as provided by Hypothesis. Reconciliation must filter by both learner and group.

## VocabularyEntry

| Field | Type | Rules |
|---|---|---|
| Id | UUID | Required; unique |
| LearnerId | UUID | Required |
| GroupId | string | Required for room-owned entries |
| DisplayText | string | 1–500 characters; preserves display spelling and punctuation |
| NormalizedText | string | Nonblank Unicode-normalized deduplication key |
| IsActive | bool | Default true; removal is scoped to this group entry |
| IsPhraseConfirmed | bool | Default false until a phrase is accepted |
| RemovedAtUtc | DateTimeOffset? | Set when removed; reactivated only by a matching sync in the same room |
| FirstImportedAtUtc | DateTimeOffset | Required |

**Uniqueness**: At most one entry per `(LearnerId, GroupId, NormalizedText)`. Identical words in different rooms have separate entries.

**Source relationship**: Annotation-to-entry source should be queried within the same learner and group. If explicit association is added, it must support multiple source annotations for a deduplicated entry.

## PracticeSession

| Field | Type | Rules |
|---|---|---|
| Id | UUID | Required |
| LearnerId | UUID | Required |
| GroupId | string? | Selected room for new sessions; null for historical sessions with unknown source |
| StartedAtUtc | DateTimeOffset | Required |
| CompletedAtUtc | DateTimeOffset? | Set after completion |
| Status | enum | Active, Completed, Abandoned |
| WordsAttempted | int | Derived from attempts |
| WordsCompleted | int | Derived from successful attempts |
| AccuracyPercent | decimal | 0–100 |
| ElapsedMilliseconds | long | Non-negative |

**Validation**: A new room-scoped session can select only active vocabulary entries owned by the selected learner and group. Entries from another group are rejected even if their IDs were supplied.

## PracticeAttempt

Existing practice-attempt fields remain unchanged. `DisplayTextSnapshot` preserves the practiced content if the vocabulary entry is removed or updated. Its session retains the room context for new sessions.

## HypothesisConnection

The learner-wide record continues to store Hypothesis user identity and enabled state. Last-sync status/timestamp becomes room-specific on `HypothesisRoom`; the token remains external configuration and is not stored in the database.

## State Transitions

- **Membership**: Unknown → Joined after a successful membership fetch; Joined → Not joined when absent from a later successful fetch. Retrieval failure does not alter membership state.
- **Room sync**: None/previous result → Success, Empty, Partial, or Failed for the selected room only.
- **VocabularyEntry**: Active → Removed/Inactive. A later successful sync may reactivate it only when the same normalized text returns for the same group.
- **PracticeSession**: Active → Completed or Abandoned. Group ID is immutable after creation.

## Legacy Data Migration

- Add room scope without deleting annotations, vocabulary entries, sessions, or attempts.
- Existing unscoped vocabulary/annotations are marked for one-time backfill. At application startup, assign them to the currently configured `Hypothesis:GroupId` and create/update its room record when available.
- If no group is configured, retain the existing entries under an explicit legacy/unassigned room identity and never silently merge them into a newly discovered room.
- Historical sessions remain readable and their group remains unknown unless it can be safely established from a deterministic stored relationship; do not infer from current configuration.
- Backfill must be idempotent and preserve display text, active state, timestamps, and attempt references.