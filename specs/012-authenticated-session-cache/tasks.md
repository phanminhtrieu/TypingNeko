# Tasks: Authenticated Session Metadata Cache

**Input**: Design documents from `specs/012-authenticated-session-cache/`

**Prerequisites**: `plan.md`, `spec.md`, `research.md`, `data-model.md`, `contracts/session-cookie.md`, `quickstart.md`

**Tests**: Included because the specification defines independent acceptance tests and the implementation plan requires cookie, mutation, account-isolation, fallback, and size validation.

**Organization**: Tasks are grouped by user story. Complete Setup and Foundational phases before story implementation.

## Phase 1: Setup

**Purpose**: Establish configurable limits for the optional cookie cache without changing authentication behavior.

- [X] T001 Define the version and conservative maximum protected-cookie byte budget for room-count caching in src/TypingNeko.App/Authentication/RoomCountCookieOptions.cs and src/TypingNeko.App/appsettings.json

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Provide a validated, compact room-count snapshot format and authoritative count query shared by all user stories.

- [X] T002 Add unit tests for versioned snapshot encoding/decoding, malformed or unsupported payloads, and oversize omission in tests/TypingNeko.App.Tests/RoomVocabularyCountSnapshotTests.cs
- [X] T003 [P] Add application tests proving active-entry counts are scoped by learner and room in tests/TypingNeko.Application.Tests/RoomVocabularyCountTests.cs
- [X] T004 Implement the compact versioned groupId-to-active-count snapshot codec and size-budget fallback in src/TypingNeko.App/Authentication/RoomVocabularyCountSnapshot.cs
- [X] T005 Implement authoritative per-room active-count queries for one learner in src/TypingNeko.Application/Services/VocabularyCountService.cs
- [X] T006 Register the count service, snapshot codec, and cookie-size options in src/TypingNeko.App/Program.cs
- [X] T007 Extend the current authenticated workspace accessor to expose only a validated room-count snapshot from the authenticated principal in src/TypingNeko.App/Authentication/CurrentWorkspaceAccessor.cs

**Checkpoint**: Snapshot codec, count source, and dependency registration are ready; story work can proceed.

---

## Phase 3: User Story 1 - Reuse Room Vocabulary Counts (Priority: P1) 🎯 MVP

**Goal**: Load active counts for each learner-owned room into the authenticated ticket and use valid cached counts for room summaries without repeating count-only reads.

**Independent Test**: Sign in with seeded active vocabulary in multiple rooms; verify the protected ticket carries only the signed-in learner's per-room counts, room summaries display those counts without count queries when present, and missing entries use learner/room-scoped authoritative reads.

### Tests for User Story 1

- [X] T008 [P] [US1] Add integration tests for Google/Development sign-in ticket enrichment with active counts for multiple rooms in tests/TypingNeko.App.Tests/RoomVocabularyCountSignInTests.cs
- [X] T009 [P] [US1] Add room-summary tests proving cached entries are used and missing entries fall back to authoritative counts in tests/TypingNeko.Application.Tests/HypothesisRoomCountCacheTests.cs

### Implementation for User Story 1

- [X] T010 [US1] Enrich the authenticated principal with its workspace claim and initial room-count snapshot before Google and Development cookie issuance in src/TypingNeko.App/Program.cs and src/TypingNeko.App/Authentication/GoogleWorkspaceClaimsTransformation.cs
- [X] T011 [US1] Update stored-room projections to use valid cached counts and query authoritative active counts only for missing rooms in src/TypingNeko.Application/Services/HypothesisSyncService.cs
- [X] T012 [US1] Pass the authenticated count snapshot into room loading on Home, Daily Practice, Vocabulary, and Typing Test pages in src/TypingNeko.App/Components/Pages/Home.razor, src/TypingNeko.App/Components/Pages/DailyPractice.razor, src/TypingNeko.App/Components/Pages/Vocabulary.razor, and src/TypingNeko.App/Components/Pages/TypingTest.razor

**Checkpoint**: User Story 1 is independently testable; valid cookie counts drive room summaries, and cache misses safely fall back.

---

## Phase 4: User Story 2 - Keep Active Vocabulary Counts Current (Priority: P1)

**Goal**: Refresh the affected room count after successful Sync or activation/deactivation and keep the live interactive UI in sync.

**Independent Test**: Sync a room successfully and with an empty result, then activate/deactivate an entry; verify each successful operation updates only the target room's ticket count and the live UI count. Verify failed Sync leaves cached counts unchanged.

### Tests for User Story 2

- [X] T013 [US2] Add endpoint tests for successful/empty/failed Sync and vocabulary activation/deactivation cookie refresh in tests/TypingNeko.App.Tests/RoomVocabularyCountRefreshTests.cs

### Implementation for User Story 2

- [X] T014 [US2] Implement a ticket refresh helper that merges updated authoritative counts while preserving the existing persistent and fixed-expiration properties in src/TypingNeko.App/Authentication/RoomVocabularyCountTicketRefresher.cs
- [X] T015 [US2] Refresh the ticket after successful or empty Sync and successful activation/deactivation, return refreshed count data, and leave the ticket unchanged after failed mutations in src/TypingNeko.App/Program.cs and src/TypingNeko.Application/Contracts/AppContracts.cs
- [X] T016 [US2] Add same-origin browser mutation helpers that call the authenticated Sync and vocabulary endpoints and return response counts in src/TypingNeko.App/wwwroot/room-mutations.js
- [X] T017 [US2] Route dashboard Sync, Daily Practice metadata Sync, and Vocabulary activation/deactivation through the browser mutation helper and update the active circuit's displayed room count from successful responses in src/TypingNeko.App/Components/Pages/Home.razor, src/TypingNeko.App/Components/Pages/DailyPractice.razor, and src/TypingNeko.App/Components/Pages/Vocabulary.razor

**Checkpoint**: User Story 2 is independently testable; completed mutations refresh the protected cookie and current UI, while failed Sync does not publish uncommitted counts.

---

## Phase 5: User Story 3 - End and Recover Session Data Safely (Priority: P1)

**Goal**: Ensure cached counts remain session-bound, non-authoritative for access, recoverable when invalid or oversized, and isolated across sign-out/account changes.

**Independent Test**: Verify unauthenticated/expired users cannot use count claims, malformed or oversized snapshots fall back without blocking sign-in, and a second account in the same browser receives only its own room counts.

### Tests for User Story 3

- [X] T018 [US3] Add security integration tests for anonymous access, expired/sign-out tickets, and account switching with distinct per-room counts in tests/TypingNeko.App.Tests/RoomVocabularyCountSecurityTests.cs
- [X] T019 [US3] Add malformed, unsupported-version, and oversized-snapshot tests proving counts fall back and sign-in remains successful in tests/TypingNeko.App.Tests/RoomVocabularyCountSnapshotTests.cs

### Implementation for User Story 3

- [X] T020 [US3] Enforce workspace binding when reading cached counts and treat absent, malformed, unsupported, or oversized maps as cache misses rather than authorization in src/TypingNeko.App/Authentication/CurrentWorkspaceAccessor.cs and src/TypingNeko.App/Authentication/RoomVocabularyCountSnapshot.cs
- [X] T021 [US3] Preserve existing logout, account-switch, and fixed 30-day expiration semantics when issuing refreshed tickets in src/TypingNeko.App/Program.cs

**Checkpoint**: User Story 3 is independently testable; cached data never grants access, crosses accounts, or prevents sign-in.

---

## Phase 6: Polish & Cross-Cutting Concerns

**Purpose**: Validate performance goals, documentation, and regression coverage across all stories.

- [X] T022 Add regression coverage that valid cached room counts avoid repeated aggregate count queries and record protected-cookie size against the configured budget in tests/TypingNeko.App.Tests/RoomVocabularyCountPerformanceTests.cs
- [X] T023 Update manual validation steps and expected cache/fallback behavior in specs/012-authenticated-session-cache/quickstart.md
- [X] T024 Run the App and Application test projects and resolve feature regressions in tests/TypingNeko.App.Tests/TypingNeko.App.Tests.csproj and tests/TypingNeko.Application.Tests/TypingNeko.Application.Tests.csproj
- [X] T025 Run git diff --check and verify no database migration or credential-bearing claim was added in specs/012-authenticated-session-cache/plan.md

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies; defines the cookie snapshot version and size budget.
- **Foundational (Phase 2)**: Depends on Setup; blocks user stories because they all require the codec, authoritative count source, and accessor.
- **User Stories (Phases 3–5)**: Depend on Foundational. Stories are prioritized equally P1, but US2 refreshes the snapshot established by US1, and US3 validates its isolation and failure behavior; implement sequentially US1 → US2 → US3 for the clearest end-to-end progression.
- **Polish (Phase 6)**: Depends on all selected stories.

### User Story Dependencies

- **US1 (P1)**: Starts after Foundational. Delivers initial ticket counts, room-summary reads, and authoritative fallback; it is the MVP.
- **US2 (P1)**: Starts after US1 because refreshed mutation tickets update the map format introduced and consumed there.
- **US3 (P1)**: Starts after US1 and US2 because it validates account/session transitions and invalid/oversized cache recovery across those flows.

### Parallel Opportunities

- T002's snapshot codec tests and T003's application count-scope tests can run in parallel after Setup because they target separate test files and behavior.
- T008 sign-in ticket tests and T009 room-summary fallback tests can run in parallel after the foundational phase; they target separate test files.
- Within US2, endpoint cookie-refresh tests can be authored independently from the JavaScript helper work, but both must pass before the story checkpoint.
- US3's security integration tests and malformed/oversize serialization tests can run in parallel because they use separate test files and focus areas.

---

## Parallel Example: User Story 1

```text
After Phase 2 completes:
- T008: Add sign-in ticket enrichment integration tests in tests/TypingNeko.App.Tests/RoomVocabularyCountSignInTests.cs
- T009: Add cached room-summary and fallback tests in tests/TypingNeko.Application.Tests/HypothesisRoomCountCacheTests.cs
Then implement T010–T012 in dependency order.
```

## Parallel Example: User Story 3

```text
After US1 and US2 complete:
- T018: Test session expiry, sign-out, and account isolation in tests/TypingNeko.App.Tests/RoomVocabularyCountSecurityTests.cs
- T019: Test malformed and oversized snapshot fallback in tests/TypingNeko.App.Tests/RoomVocabularyCountSnapshotTests.cs
Then complete T020–T021.
```

## Implementation Strategy

### MVP First (User Story 1)

1. Complete Setup and Foundational phases.
2. Implement US1 sign-in enrichment and count-aware room loading.
3. Run US1 tests independently and confirm both cached and cache-miss behavior.
4. Stop for review/demo if required; do not claim Sync refresh is complete until US2 ships.

### Incremental Delivery

1. Setup + Foundation: codec, size budget, authoritative query, accessor.
2. US1: initial per-room counts in the ticket and count-aware room summaries (MVP).
3. US2: refresh ticket and live UI after successful Sync/activation changes.
4. US3: validate expiry, logout, malformed/oversize fallback, and account switching.
5. Polish: verify round-trip/query reduction, cookie-size budget, and complete test suites.

---

## Notes

- Every task must be completed as a checkbox and every task description names the target file path(s).
- `[P]` appears only where tasks target independent files/behavior and have no prerequisite implementation dependency.
- The cache includes aggregate active counts keyed per room only; no words, names, tag lists, room lists, credentials, or authorization state.
- Same-origin browser requests are required for cookie refresh from Interactive Server UI; do not use server-side HTTP requests without the browser cookie or set cookies from circuit events.
