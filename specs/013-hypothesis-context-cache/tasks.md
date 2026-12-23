# Tasks: Hypothesis Context Cache

**Input**: Design documents from `specs/013-hypothesis-context-cache/`

**Prerequisites**: [plan.md](plan.md), [spec.md](spec.md), [research.md](research.md), [data-model.md](data-model.md), [quickstart.md](quickstart.md)

**Tests**: Acceptance and independent-test scenarios are specified in `spec.md`, and `quickstart.md` requires automated validation. Add focused regression tests for cache behavior and the preload readiness gate; no TDD workflow was requested.

**Organization**: Tasks are grouped by user story so each story can be verified independently. The application already has persisted annotation context fields, cold-fetch handling, database preload support, and a client session map. The remaining user-facing requirement is to finish the preload readiness gate so cached context is ready before typing begins.

## Phase 1: Setup

**Purpose**: Project initialization and shared structure.

No setup tasks are needed: the .NET solution, Application test project, EF Core providers, and annotation-context schema are already in place.

---

## Phase 2: Foundational

**Purpose**: Blocking prerequisites shared by all user stories.

No foundational tasks are needed: `HypothesisAnnotation` already persists learner/room-scoped context and existing services enforce session and ownership checks. No schema migration or external contract is planned.

---

## Phase 3: User Story 1 - Load and Save Context (Priority: P1) 🎯 MVP

**Goal**: On a context cache miss, extract a valid sentence from the annotation's source page, persist its text and match range, and return it; failed extraction remains recoverable and uses a saved selector-derived excerpt when possible.

**Independent Test**: Resolve an uncached annotation with a controlled source provider; verify a valid sentence and match offsets are persisted and returned. Simulate an unavailable source and verify the result is recoverable, a valid selector excerpt can be shown, and no fabricated full sentence is saved.

### Tests and implementation for User Story 1

- [X] T001 [US1] Add a cold-cache service test that returns and persists a valid extracted sentence and match range in tests/TypingNeko.Application.Tests/VocabularyContextServiceTests.cs
- [X] T002 [US1] Add source-fetch failure and durable selector-excerpt tests that verify unavailable results and excerpt reuse in tests/TypingNeko.Application.Tests/VocabularyContextServiceTests.cs

**Checkpoint**: First retrieval is persisted; if full extraction fails, a usable excerpt is immediately available and does not trigger repeated source-page requests.

---

## Phase 4: User Story 2 - Reuse Saved Context (Priority: P1)

**Goal**: Serve a valid saved context from the database indefinitely until source metadata changes, and preload reusable contexts before allowing typing so a cache-hit reveal is immediate.

**Independent Test**: Start a session with aged saved context and a delayed preload. Verify typing input stays disabled until preload finishes, the context is then ready in the client session map, and correct word completion renders it without an extra server callback or source provider call. Verify a preload failure or empty result still enables practice and retains normal reveal-time fallback for misses.

### Tests and implementation for User Story 2

- [X] T003 [P] [US2] Update cache policy tests to require available context to remain fresh after seven days and unavailable context to retain its fifteen-minute retry interval in tests/TypingNeko.Application.Tests/AnnotationContextCacheTests.cs
- [X] T004 [US2] Change AnnotationContextCachePolicy.IsFresh so valid available context does not expire by age while unavailable results retain their retry interval in src/TypingNeko.Application/Services/AnnotationContextCachePolicy.cs
- [X] T005 [US2] Add a warm-read service test that confirms a persisted context older than seven days is returned without calling ISourcePageProvider in tests/TypingNeko.Application.Tests/VocabularyContextServiceTests.cs
- [X] T006 [US2] Add preload-readiness tests proving reusable context is returned only for the active learner, room, session, and requested IDs in tests/TypingNeko.Application.Tests/VocabularyContextServiceTests.cs
- [X] T007 [US2] Gate typing input on preload completion and render a preloaded context synchronously while allowing input after preload failure or an empty result in src/TypingNeko.App/Components/Pages/TypingTest.razor.js
- [X] T008 [US2] Expose preload completion to the typing UI, show a clear readiness indicator, and keep typing input unavailable until the result is applied in src/TypingNeko.App/Components/Pages/TypingTest.razor
- [X] T009 [US2] Add app-level coverage that the preload callback rejects stale session IDs and cannot return another learner's or room's contexts in tests/TypingNeko.App.Tests/VocabularyContextPreloadTests.cs

**Checkpoint**: The learner cannot race the preload; all saved full contexts and usable excerpts are ready before typing accepts input, and a cache-hit reveal has no per-word server/source request.

---

## Phase 5: User Story 3 - Refresh and Protect Saved Context (Priority: P2)

**Goal**: Invalidate saved context only after a successful room sync changes an annotation's source identity or selectors, preserve saved context on sync failure, and maintain learner/room isolation.

**Independent Test**: Sync changed annotation metadata successfully and verify its saved context is invalidated for lazy refresh; simulate failed sync and verify saved context remains. Resolve identical vocabulary for separate learners/rooms and verify contexts do not cross boundaries.

### Tests and implementation for User Story 3

- [X] T010 [P] [US3] Extend room sync tests to verify a successful source URI, highlight, or selector change invalidates only the changed annotation's cached context and a failed sync preserves its prior context in tests/TypingNeko.Application.Tests/HypothesisRoomSyncTests.cs
- [X] T011 [P] [US3] Add context resolution tests proving identical vocabulary in different learners or rooms returns only each session's own saved contexts in tests/TypingNeko.Application.Tests/VocabularyContextServiceTests.cs

**Checkpoint**: Successful changes refresh lazily on the next request, failed sync leaves last-successful data intact, and no context crosses workspace or room boundaries; preload remains session scoped.

---

## Phase 6: Polish & Cross-Cutting Concerns

**Purpose**: Validate the complete behavior and preserve existing database/provider compatibility.

- [X] T012 Run baseline cache, persistence, sync, and app ownership tests in tests/TypingNeko.Application.Tests/ and tests/TypingNeko.App.Tests/ (baseline run passed before the preload-readiness requirement was added)
- [X] T013 Add delayed-preload, failure-release, and stale-session tests for client preload completion ordering in tests/TypingNeko.App.Tests/TypingContextPreloadTests.mjs
- [X] T014 Run node --test tests/TypingNeko.App.Tests/TypingContextPreloadTests.mjs and the full TypingNeko.slnx test suite; verify preload failure/empty results release typing input and preserve reveal-time fallback in tests/TypingNeko.Application.Tests/VocabularyContextServiceTests.cs and tests/TypingNeko.App.Tests/VocabularyContextPreloadTests.cs

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No work required; solution and test structure already exist.
- **Foundational (Phase 2)**: No work required; annotation persistence, source fetching, ownership boundaries, and a reusable-context query already exist.
- **User Stories (Phases 3–5)**: Existing US1 and US3 behaviors are implemented. The remaining US2 readiness gate must be completed before the immediate-display requirement is satisfied.
- **Polish (Phase 6)**: Depends on the US2 readiness implementation and its tests.

### User Story Dependencies

- **User Story 1 (P1)**: Implemented; cold load persists results and falls back to saved quote selectors.
- **User Story 2 (P1)**: Persistence and cache policy are implemented, as is background preload. The readiness gate remains incomplete. T006 verifies preload scoping before T007/T008 wire it into typing readiness; T009 validates the app interop boundary.
- **User Story 3 (P2)**: Existing sync invalidation, failure preservation, and room/workspace isolation tests are implemented. The preload must continue to obey the same ownership boundaries.

### Within Each User Story

- Complete T006 before enabling the readiness gate, verifying session/learner/room/request-ID scoping.
- T007 and T008 modify different files and can proceed in parallel after T006; coordinate the readiness signal shared between JS and Razor.
- Complete T009 after the callback and UI readiness behavior exist.
- Complete delayed-preload acceptance T013 after T007–T009.
- No model, migration, public API endpoint, or new external contract task is required.

### Parallel Opportunities

- T007 and T008 can run in parallel after T006 because they modify the JavaScript typing controller and Razor UI separately; agree on the readiness signal before implementation.
- T010 and T011 are already complete and target distinct files; their tests can run in parallel if rerun.

## Parallel Example: Client Readiness Gate

```text
Task: T007 — Gate typing input on preload completion in src/TypingNeko.App/Components/Pages/TypingTest.razor.js
Task: T008 — Show preload readiness and disable typing in src/TypingNeko.App/Components/Pages/TypingTest.razor
```

## Implementation Strategy

### MVP First

US1 cold-fetch persistence and selector-excerpt fallback are already implemented and tested; these do not alone satisfy the latest immediate-display requirement.

### Incremental Delivery

1. Verify the database preload query is scoped to the current session, learner, room, and requested IDs (T006).
2. Implement the JavaScript input gate and synchronous cached rendering alongside the Razor readiness indicator (T007–T008).
3. Validate interop/session behavior and delayed-preload ordering (T009, T013).
4. Run all validation commands in the quickstart and the full solution suite (T012, T014).

### Suggested MVP Scope

Finish **US2 tasks T006–T009**, then T013. Existing database persistence and background preload alone do not guarantee immediate display; the MVP is the readiness gate plus a delayed-preload acceptance test.

## Notes

- `[X]` indicates tasks already completed by the preceding implementation session; `[ ]` indicates remaining implementation work.
- Every task has a sequential ID, checkbox, exact source/test path, and a story label only within user-story phases.
- `[P]` marks only tasks that can work on different files without waiting on incomplete tasks.
- Do not refetch source pages for all words during session preload; preload only database-reusable full contexts and selector-derived excerpts.
- A preload query must fail closed on invalid/mismatched session, learner, room, or vocabulary IDs. An empty result or transient preload error must still release practice input and preserve the existing context-resolution fallback.
