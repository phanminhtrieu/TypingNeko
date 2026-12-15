# Quickstart Validation: Hypothesis Room Vocabulary Sync

## Prerequisites

- .NET 10 SDK.
- A Hypothesis account/API token with access to at least two groups.
- At least one group with a `vocab`-tagged highlight and another group with a different vocabulary set (or no matching words).
- SQLite database configured by the application.

## Configure and run

From the repository root, configure the API token using user secrets (do not commit it), then start the app:

```powershell
dotnet user-secrets set "Hypothesis:ApiToken" "YOUR_TOKEN" --project src/TypingNeko.App/TypingNeko.App.csproj
dotnet restore TypingNeko.slnx
dotnet run --project src/TypingNeko.App/TypingNeko.App.csproj
```

The prior single-group setting `Hypothesis:GroupId` may be used only to assign legacy unscoped data during startup backfill; it must not trigger a bulk sync.

## Automated validation

```powershell
dotnet test TypingNeko.slnx
```

Required focused test coverage is listed in [the plan](./plan.md#phase-2-implementation-work-areas) and detailed entity rules in [the data model](./data-model.md).

## Scenario 1: Discover joined rooms

1. Open the dashboard with a valid token for an account belonging to two or more groups.
2. Verify each joined group appears once with a recognizable name/identity and its own word count and sync state.
3. Verify that no single action offers to sync all groups.

**Expected**: Membership is loaded without importing annotations; each group is a separate choice.

## Scenario 2: Sync one group only

1. Record each room's vocabulary count and status.
2. Select Sync on one room card.
3. Wait for the room-specific outcome.

**Expected**: Only the selected group's words/count/status change. The other room remains unchanged. The UI identifies which room was synchronized.

## Scenario 3: Verify word and removal isolation

1. Ensure the same highlighted word is tagged in two groups.
2. Sync each group separately and open each group's vocabulary view.
3. Remove the word from one group's view.

**Expected**: Each group has its own entry; removing one does not remove/deactivate the other.

## Scenario 4: Practice within a group

1. Open Practice from one room card.
2. Complete a session and inspect the session result/history.
3. Attempt to supply an entry from another room through a service/API test.

**Expected**: The session uses only the chosen room's entries and is attributed to that room; cross-room entry selection is rejected.

## Scenario 5: Empty room and membership list

1. Sync a joined room with no `vocab` annotations.
2. Test an account whose joined-room endpoint returns an empty list.

**Expected**: The room displays an empty sync result without deactivating vocabulary in other rooms. An empty membership list is distinct from a failed membership request.

## Scenario 6: Failure isolation

1. Successfully sync at least two rooms.
2. Cause a subsequent request for one selected room to fail (for example, simulate an API/network failure in the test client).

**Expected**: The selected room reports failure and retains its last successful words; all other rooms and sync states are unchanged.

## Scenario 7: Existing data migration

1. Start from a database created by the previous application version containing vocabulary and practice attempts.
2. Run the new app once with the prior `Hypothesis:GroupId` configured, then run it again.
3. Repeat without that setting in a disposable database.

**Expected**: Startup backfill is idempotent; entries, active/removal state, attempts, and historical results remain. Existing entries are assigned to the configured group when available or remain visibly legacy/unassigned otherwise.