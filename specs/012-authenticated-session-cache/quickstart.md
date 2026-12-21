# Quickstart: Validate Authenticated Room-Count Cache

## Prerequisites

- .NET 10 SDK and restored solution dependencies.
- The repository's test database configuration available to the integration-test factory (the App tests use their configured test database).
- For a manual end-to-end check, Google sign-in configured and a learner connected to Hypothesis with at least two rooms.

## Automated validation

From the repository root:

1. Run the application test project: `dotnet test tests/TypingNeko.App.Tests/TypingNeko.App.Tests.csproj`.
2. Run the application-layer test project: `dotnet test tests/TypingNeko.Application.Tests/TypingNeko.Application.Tests.csproj`.
3. Run `git diff --check`.

Expected results:

- Cookie authentication tests still verify HttpOnly/Secure behavior, 30-day fixed expiration, sign-out, and account separation.
- App integration tests decode the protected ticket and verify its versioned map contains only per-room active counts for the authenticated workspace.
- Sync success and empty results refresh the affected room count; failed Sync does not refresh from failed changes.
- Successful activation/deactivation refreshes the count, while failures and other rooms remain unchanged.
- Missing/malformed/oversized cache data falls back to authoritative scoped queries without granting access or breaking sign-in.

## Manual end-to-end scenario

1. Sign in and open the room dashboard. Note active vocabulary counts for at least two rooms.
2. Open Daily Practice, Vocabulary, and Typing Test pages for those rooms; verify the displayed counts match the dashboard and are learner/room scoped.
3. Sync one room with a known addition or removal and verify its count updates after the successful response. Verify the other room's count is unchanged.
4. Deactivate an active vocabulary entry, then reactivate it if the UI supports it; verify only the selected room's count changes after each successful save.
5. Cause a Sync failure (for example, temporarily make the Hypothesis connection unavailable); verify no count is refreshed based on the failed attempt.
6. Sign out and sign in as another learner; verify the prior learner's room counts are not available.
7. Inspect protected cookie size in the browser/network tools and confirm it stays under the configured total-cookie budget. If room volume exceeds the budget, verify sign-in still succeeds and uncached counts are loaded through the authenticated fallback.

The ticket format and refresh rules are specified in [contracts/session-cookie.md](contracts/session-cookie.md); entity semantics are in [data-model.md](data-model.md).
