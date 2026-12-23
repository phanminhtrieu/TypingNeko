# Quickstart: Practice Input Focus

## Prerequisites

- .NET 10 SDK installed.
- Repository dependencies restored for the solution.
- A configured local app environment and an authenticated learner with at least one room containing practice words. For the daily route, the room must have a section for today.

## Automated validation

From the repository root, run the app test suite:

```powershell
dotnet test tests/TypingNeko.App.Tests/TypingNeko.App.Tests.csproj
```

Then run the full solution tests:

```powershell
dotnet test TypingNeko.slnx
```

Expected: all app and solution tests pass; no changes occur to practice scoring or session behavior.

## Browser validation

1. Start the app using the repository's configured HTTPS launch profile and sign in.
2. From the dashboard, activate Start Daily Practice, choose a room that has a section today, and wait for the first word.
3. Without clicking the word or practice area, type the first correct character. Confirm that the typed state updates and the character is not lost.
4. Complete a word and advance to the next one. Confirm typing can continue immediately while focus remains on the typing target.
5. Press Tab to move to the word trace. Confirm a subsequent practice update does not steal focus from the trace unless the user chooses the typing target again.
6. Repeat with direct room practice and with a daily session opened from an available schedule date.
7. Check an empty/unavailable room state and a completed session: neither should focus an unavailable typing target; the existing completion result behavior remains intact.

## Expected outcomes

- The dashboard → room selection → daily practice path and other existing paths present an active, keyboard-ready target without an extra click.
- The first character after the target appears is processed normally.
- Word progression does not disrupt typing focus, and intentional focus movement is respected.
- Empty and completed states do not present a typing target as ready.

For transient state definitions, see [data-model.md](data-model.md); user-facing acceptance requirements are in [spec.md](spec.md).