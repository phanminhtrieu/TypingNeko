# Quickstart: Validate Hypothesis Context Cache

**Feature**: `013-hypothesis-context-cache`

This guide describes validation scenarios for the existing Blazor typing flow and database-backed annotation context. See [data-model.md](data-model.md) for persistence state and [research.md](research.md) for architectural choices.

## Prerequisites

- .NET 10 SDK.
- Repository dependencies restored for [TypingNeko.slnx](../../TypingNeko.slnx).
- A test database fixture supported by the application test suite (SQLite in-memory or the existing configured provider).
- An authenticated learner with an imported room annotation containing a valid source URI and quote selector.

## Automated Validation

Run focused context and cache tests, followed by application tests:

```powershell
dotnet test tests/TypingNeko.Application.Tests/TypingNeko.Application.Tests.csproj --filter "FullyQualifiedName~AnnotationContextCacheTests|FullyQualifiedName~VocabularyContextAggregationTests"
dotnet test tests/TypingNeko.Application.Tests/TypingNeko.Application.Tests.csproj
dotnet test tests/TypingNeko.App.Tests/TypingNeko.App.Tests.csproj
```

Expected results:

- A first request invokes the controlled source provider, persists valid sentence text and match offsets, and returns available context.
- A second request returns the saved context without invoking Hypothesis or the source provider, even after the available context timestamp is older than seven days.
- At practice-session start, saved contexts and usable selector excerpts finish preloading before the typing input accepts keystrokes; completing a word with preloaded context displays it synchronously.
- Simulating a slow database preload keeps typing input disabled until the preload completes, preventing a race where the learner finishes a word before its context is ready.
- If database preload fails or finds no saved context, the practice UI reports readiness and allows typing; uncached context continues through the recoverable reveal-time flow.
- A preload failure or no saved contexts still allows practice after the preload attempt completes; a later context miss follows the existing recoverable lookup flow.
- A miss after source identity/selector change fetches and persists context for the updated source.
- Failed room sync leaves the existing context untouched.
- Failed external extraction does not fail practice; it returns a saved selector-derived excerpt when available and avoids repeat source-page requests. If no excerpt can be built, the unavailable result can be retried after the negative-cache interval.
- A learner/session/room boundary mismatch returns no other workspace's context.
- Existing context aggregation, selector excerpt fallback, and source URL safety tests continue to pass.

## Manual End-to-End Validation

1. Sign in to a learner workspace and synchronize a room containing an annotation with a valid source page and identifiable quote.
2. Start a room-scoped practice session, complete the target correctly, and reveal its context. Confirm the sentence and highlighted range are displayed.
	- Verify the typing control is not active until saved contexts have finished preloading, then confirm a saved result appears immediately after correct completion.
3. Simulate Hypothesis and source-page unavailability after the first successful load; revisit or repeat the context request. Confirm the database-backed sentence still appears.
4. Change an annotation's source URI or quote selector in Hypothesis and successfully synchronize the room. Request its context again and confirm that the updated source is resolved and saved.
5. Repeat with a failed room sync. Confirm previously saved context remains available.
6. Sign in as a different learner with the same vocabulary text and verify no context from the first workspace is visible.

## Success Evidence

- Capture the provider-call count for cold and warm reads; it should be one on first retrieval and zero on a valid saved-context repeat.
- Confirm context persistence after the first read using a fresh application service/database context.
- Confirm cache hit behavior without access to the Hypothesis credential; a warm read must not depend on the Hypothesis API or source-page availability.
- Ensure all listed test projects exit successfully before implementation is considered complete.
