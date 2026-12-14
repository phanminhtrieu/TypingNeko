# Quickstart Validation: Hypothesis Vocabulary Typing Practice

## Prerequisites

- .NET 10 SDK
- A Hypothesis account with at least one highlight tagged `vocab`
- A Hypothesis API token with permission to read the relevant account annotations
- SQLite support provided by the .NET application

## Run

From the repository root:

```powershell
dotnet restore
dotnet run --project src/TypingNeko.App
```

Open the URL printed by the Blazor Server host.

## Validation Scenario 1: Import a tagged highlight

1. Highlight a single word on a web page in Hypothesis.
2. Add the tag `vocab` to the annotation.
3. Open TypingNeko and run **Sync from Hypothesis**.
4. Confirm the vocabulary list contains the highlighted word.

**Expected result**: The word appears in the list within 30 seconds of sync, and source annotation information is available.

## Validation Scenario 2: Start and complete a test

1. Search for or select an imported vocabulary entry.
2. Start a typing session.
3. Type the displayed word exactly.
4. Continue through every selected entry.

**Expected result**: Character-level feedback appears while typing, and the session summary reports words attempted, completed, accuracy, and elapsed time.

## Validation Scenario 3: Retry an incorrect entry

1. Start a session with at least one word.
2. Submit an intentionally incorrect response.
3. Confirm incorrect characters are identified.
4. Submit the correct response.

**Expected result**: The learner can retry without restarting the session.

## Validation Scenario 4: Deduplicate repeated imports

1. Tag the same word in two Hypothesis annotations, with no meaningful capitalization difference.
2. Sync twice.
3. Open the vocabulary list.

**Expected result**: Only one active entry represents the word.

## Validation Scenario 5: Remove and preserve history

1. Complete at least one typing attempt.
2. Remove the practiced vocabulary entry.
3. Reopen progress history.

**Expected result**: The entry is excluded from future practice, but the historical session and attempt remain available.

## Validation Scenario 6: Temporary sync failure

1. Disconnect network access or use an invalid read configuration.
2. Run sync.
3. Return to the vocabulary list.

**Expected result**: A failure status is displayed and the last successfully imported list remains usable.

## Validation Scenario 7: Empty account

1. Use an account with no annotations tagged `vocab`.
2. Run sync.

**Expected result**: A clear empty state explains how to add a tagged highlight and no typing session starts.

## Contracts

- Application API contracts: [contracts/application-api.md](./contracts/application-api.md)
- Hypothesis integration contract: [contracts/hypothesis-api.md](./contracts/hypothesis-api.md)
- Domain rules: [data-model.md](./data-model.md)
