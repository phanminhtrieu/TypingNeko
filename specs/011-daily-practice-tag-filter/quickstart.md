# Quickstart: Validate Daily Practice Tag Filter

## Prerequisites

- .NET SDK compatible with `TypingNeko.slnx` is installed.
- The app's normal local database configuration and authenticated learner workspace are available.
- The learner has a synced room with words annotated under at least two configured tags.

## Automated validation

From the repository root, run the focused application and service suites:

```powershell
dotnet test tests/TypingNeko.Application.Tests/TypingNeko.Application.Tests.csproj
dotnet test tests/TypingNeko.App.Tests/TypingNeko.App.Tests.csproj
```

Expected result: both commands pass. Tests cover tag matching, assignment identity and migration behavior, schedule/date counts, start/restart continuity, chooser defaults/actions, keyboard interaction, and room/date routing.

## Manual end-to-end scenarios

1. Open `/daily` and select a room with multiple configured tags.
2. Verify a popup shows each configured tag selected by default.
3. Unselect one tag and verify the other tag states do not change; select all and verify every configured tag becomes selected.
4. Confirm a subset and verify today's practice starts when a matching section exists; otherwise verify the room schedule opens with today selected.
5. For a date containing words from both selected and unselected tags, verify only words matching at least one selected tag appear. Verify the schedule word count follows the same filter.
6. Browse a different date/week and back. Verify the selection remains applied. Start a section, return to its schedule, and verify its completion/progress state is associated with that tag set.
7. Repeat with a different tag set for the same room and date. Verify it has its own section and progress; return with the original set and verify the original section is resumed.
8. Cancel the popup and verify no practice starts and the room choices remain available. Deselect every tag and verify confirmation is unavailable with guidance to select at least one.
9. Verify an explicitly empty configured-tag list bypasses the chooser and retains existing Daily Practice behavior.
10. Use keyboard-only navigation to toggle tags, select all, cancel, and confirm.

## Persistence and compatibility checks

- Apply both SQLite and PostgreSQL migration tracks to databases containing pre-feature Daily Practice assignments.
- Verify existing assignment IDs, word snapshots, linked sessions, and attempts remain intact and that prior all-tags behavior can reopen those sections.
- Verify a filtered assignment and a different filtered assignment for the same room/date do not share section words or completion state.

See the [tag-selection contract](contracts/daily-practice-tag-selection.md) and [data model](data-model.md) for validation and identity details.
