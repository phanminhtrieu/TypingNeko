# Data Model: Daily Practice Mode

## Hypothesis Annotation (extension)

Add the source creation timestamp from Hypothesis.

| Field | Type | Constraints / meaning |
|---|---|---|
| `CreatedAtUtc` | DateTimeOffset? | Nullable source creation instant; map Hypothesis `created`; immutable after first known value |

`UpdatedAtUtc` remains the edit/sync timestamp and is never used to infer `CreatedAtUtc`. Existing rows keep `CreatedAtUtc = null` until a later Hypothesis sync supplies the source value; no timestamp backfill is performed from update/import times. An annotation is eligible under the existing room, configured-tag, and nonblank-highlight rules.

## Daily Practice Assignment

Represents a stable snapshot of all eligible annotations from one learner, one Hypothesis room, and one selected local calendar date.

| Field | Type | Constraints / meaning |
|---|---|---|
| `Id` | Guid | Primary key |
| `LearnerId` | Guid | Required owner; all reads and writes are learner-scoped |
| `GroupId` | string | Required source room ID |
| `PracticeDate` | DateOnly | Required local calendar date, persisted as SQL `date` |
| `TimeZoneId` | string | IANA timezone used to interpret the date and pin its UTC interval |
| `CreatedAtUtc` | DateTimeOffset | Assignment creation instant for audit/debugging |

**Uniqueness**: `(LearnerId, GroupId, PracticeDate)`. The schema migration retires any provisional random/capped assignments from the earlier implementation by clearing their nullable session links and removing their assignment snapshots; the associated sessions and attempts remain in practice history.
**Relationships**: One assignment has 1..N ordered assignment words and zero or more practice sessions. A date with no eligible annotations has no assignment.  
**State**: Existence means section assigned; completion is derived when at least one linked session is completed.

## Daily Practice Assignment Word

An immutable entry corresponding to one qualifying source annotation. Repeated/identical highlighted text from distinct annotations remains represented once per annotation, as the clarified count is annotation-based.

| Field | Type | Constraints / meaning |
|---|---|---|
| `Id` | Guid | Primary key and daily typing target identity |
| `AssignmentId` | Guid | Required parent assignment; cascade delete with assignment |
| `SourceAnnotationId` | string | Required Hypothesis annotation ID, unique within assignment |
| `VocabularyEntryId` | Guid? | Optional reference to the room's deduplicated vocabulary row; not used as the unique daily target identity |
| `Ordinal` | int | Stable presentation order; unique within assignment |
| `DisplayTextSnapshot` | string | Required text shown to learner; survives later source edits/removal |

**Uniqueness**: `(AssignmentId, Ordinal)` and `(AssignmentId, SourceAnnotationId)`. There is no 25-word cap. Every qualifying annotation is included; duplicates from the same source annotation are not repeated.

## Practice Session (extension)

Existing practice session gains an optional `DailyPracticeAssignmentId` foreign key. Null preserves every existing room-mode session. A linked session must match the assignment learner and room. Its targets are assignment-word IDs and its display text comes from the immutable snapshots. Add an optional `DailyPracticeAssignmentWordId` to attempts (or an equivalent daily target identity) so two distinct annotations with identical text/vocabulary IDs can be tracked independently. Completing a session requires successful attempts for every assigned word; completion remains derived from completed linked sessions.

## Week Selection (view state; not persisted)

The weekly selector is a view model containing Monday start date, seven consecutive local `DateOnly` values, selected date, browser IANA timezone identifier, and per-day availability/completion/section status. Future date controls are disabled. The selected date may be today or earlier; days with no eligible annotation are unavailable for starting.

## Date interval and validation rules

1. For a selected local date, derive its UTC interval from local midnight at the start of the date and local midnight at the following date, using the assignment/browser timezone; query `CreatedAtUtc >= startUtc && CreatedAtUtc < endUtc`.
2. Do not truncate `CreatedAtUtc` to a UTC date and do not compute the next boundary as `startUtc + 24 hours`; DST transition days may be shorter or longer.
3. Query is scoped by learner, selected room, current annotation eligibility, and the exact local-date interval.
4. Dates with no qualifying annotations do not create an assignment, do not borrow words from other dates, and do not start an empty session.
5. A new assignment snapshots every qualifying annotation in stable order, with no count cap. Concurrent requests must return the same uniquely keyed assignment.
6. An existing assignment is immutable when annotations are later added, edited, removed, or retagged; subsequent attempts use its original source annotation IDs and text snapshots.
7. A linked session uses assignment-word IDs as daily typing target identities, allowing distinct annotations with the same vocabulary text to count and complete independently.
8. No selected date later than the current local date in the resolved timezone may be selected or started; application services enforce this server-side.
9. If a legacy annotation lacks `CreatedAtUtc`, it is not assigned to a day; the UI indicates source-date data is unavailable and directs the learner to sync. Never substitute `UpdatedAtUtc` or vocabulary import time.
10. Store the resolved timezone on an assignment so repeated visits to that local date preserve the same UTC date interval if the browser timezone changes later.

## Entity relationships

```text
Learner 1 ── * DailyPracticeAssignment * ── 1 HypothesisRoom (by GroupId)
HypothesisAnnotation 1 ── 0..* DailyPracticeAssignmentWord (one per assignment containing it)
DailyPracticeAssignment 1 ── 1..* DailyPracticeAssignmentWord
DailyPracticeAssignment 1 ── * PracticeSession (optional link on legacy sessions)
DailyPracticeAssignmentWord 1 ── * PracticeAttempt (daily targets)
PracticeSession 1 ── * PracticeAttempt
```
