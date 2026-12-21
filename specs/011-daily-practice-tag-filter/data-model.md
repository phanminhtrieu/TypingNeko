# Data Model: Daily Practice Tag Filter

## Vocabulary Tag Selection (view and navigation state)

The learner's selected tags for a Daily Practice entry flow are a subset of the existing `Learner.VocabularyTagsJson` configuration.

| Field | Type | Constraints / meaning |
|---|---|---|
| `SelectedTags` | string collection | Non-empty for confirmed selection; every item must match a currently configured tag for the authenticated learner; matching is case-insensitive and ignores surrounding whitespace |
| `SelectionFingerprint` | string | Deterministic identity for the normalized set; order-independent and scoped in use by learner, room, and date |

- The chooser initially selects all configured tags.
- The selection is temporary navigation state, not a persisted default or a mutation to configured tags.
- Canonical identity is computed by trimming and case-normalizing each value, sorting the normalized values ordinally, and hashing the canonical representation. The same set in a different UI order must produce the same identity.
- A learner with an explicit empty configured tag list follows the existing no-chooser behavior; a confirmed non-empty selection cannot be created from it.
- Request-supplied values are untrusted and must be checked against the authenticated learner's configured tag list before service use.

## Daily Practice Assignment (extension)

A stable section now represents one learner, one room, one local practice date, and one selected tag set.

| Field | Type | Constraints / meaning |
|---|---|---|
| `Id` | Guid | Primary key |
| `LearnerId` | Guid | Required owner; all reads and writes are learner-scoped |
| `GroupId` | string | Required Hypothesis room ID |
| `PracticeDate` | DateOnly | Required local calendar date |
| `TimeZoneId` | string | Existing timezone used to interpret the date and pin its UTC interval |
| `TagSelectionKey` | string | Required stable identity for the selected set; a reserved legacy identity denotes pre-feature assignments |
| `SelectedTagsJson` | string | Canonical selected-tag snapshot for new assignments; legacy rows retain a legacy marker and are interpreted as their established all-tags section |
| `CreatedAtUtc` | DateTimeOffset | Assignment creation instant for audit/debugging |

**Uniqueness**: `(LearnerId, GroupId, PracticeDate, TagSelectionKey)`.

**Relationships**: Assignment words and linked practice sessions remain as currently modeled. Their existing relationship makes section progress distinct as long as assignment identity differs by tag set.

**Legacy migration**: Existing assignments retain IDs, word snapshots, sessions, and attempts. Each receives the reserved legacy selection key and legacy snapshot marker. Existing unique learner/room/date indexing is replaced by the selection-aware key. On all-configured-tag entry, the service may reuse the legacy assignment so the historical, pre-filter section remains available; later filtered sets create separate assignments. Do not infer prior selected tags from a learner's current settings.

## Daily Practice Assignment Word

No schema or semantic change. Each immutable word remains one source annotation within one assignment. Distinct selected sets can therefore have separate snapshots of the same source annotation without sharing session progress.

## Practice Session and Practice Attempt

No entity shape change required. `PracticeSession.DailyPracticeAssignmentId` and daily target attempt identity continue to attach session history to exactly one assignment. Distinct tag-set assignments provide the separation required by the accepted clarification.

## Schedule view model

Each displayed day is evaluated for the current selected-set fingerprint. `HasSection`, `IsCompleted`, `WordCount`, and `AssignmentId` must refer only to the matching learner + room + date + selection identity. Counts for an unassigned date use the same selected tags as section creation.

## Eligibility and validation rules

1. A selected annotation must be in the requested learner's room and exact local date interval, have a nonblank highlight, and match at least one selected tag (OR semantics).
2. A selected tag must be an existing configured tag for the authenticated learner, matched case-insensitively after trimming.
3. An empty set cannot be confirmed; the no-configured-tags bypass preserves the existing behavior without presenting a chooser.
4. All-selected is semantically the complete configured tag set. Its order does not affect identity.
5. The same canonical selected set on the same learner/room/date resolves to the same assignment; another set resolves to a separate assignment and section progress.
6. Existing assignment snapshots and linked history are retained through migration. Do not rewrite old word snapshots based on changed tag configuration.
7. Filtered eligibility applies to schedule counts, availability, section creation/reconciliation, start, and repeat practice. No unmatched words are silently substituted.
8. Week/date calculations and future-day restrictions remain unchanged.

## Entity relationships

```text
Learner 1 ── * DailyPracticeAssignment
DailyPracticeAssignment identity = (Learner, Room, LocalDate, TagSelectionKey)
DailyPracticeAssignment 1 ── 1..* DailyPracticeAssignmentWord
DailyPracticeAssignment 1 ── * PracticeSession
DailyPracticeAssignmentWord 1 ── * PracticeAttempt
```
