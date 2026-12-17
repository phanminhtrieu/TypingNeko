# Tasks: Google Sign-In, Hypothesis API, and Tag Management

**Input**: Design documents in `specs/003-hypothesis-api-tag-management/`  
**Prerequisites**: [plan.md](./plan.md), [spec.md](./spec.md), [data-model.md](./data-model.md), [contracts/google-auth-and-hypothesis.md](./contracts/google-auth-and-hypothesis.md), [research.md](./research.md), [quickstart.md](./quickstart.md)

**Tests**: Included because the plan explicitly requires authentication, cross-user isolation, migration, credential, and sync validation.

## Phase 1: Setup

- [X] T001 [P] Add the ASP.NET Core OpenID Connect authentication package to `src/TypingNeko.App/TypingNeko.App.csproj`.
- [X] T002 [P] Add the ASP.NET Core test-host package to `tests/TypingNeko.App.Tests/TypingNeko.App.Tests.csproj` for authenticated route integration tests.

## Phase 2: Foundational Identity and Data Safety

**Purpose**: Establish stable Google identity and safely resolve the existing single-user profile before any feature-specific user data is exposed.

- [X] T003 [P] Add Google-subject workspace mapping tests, including changed email and two distinct identities, in `tests/TypingNeko.Application.Tests/GoogleWorkspaceServiceTests.cs`.
- [X] T004 [P] Add legacy-user data preservation and designated-owner migration tests in `tests/TypingNeko.Application.Tests/DatabaseMigrationTests.cs`.
- [X] T005 Add `GoogleSubject` and `GoogleEmail` to `Learner`, configure a unique subject index in `TypingNekoDbContext`, and add matching SQLite and PostgreSQL migrations/snapshots in `src/TypingNeko.Domain/Entities/Learner.cs`, `src/TypingNeko.Infrastructure/Persistence/TypingNekoDbContext.cs`, `src/TypingNeko.Infrastructure/Persistence/Migrations/`, and `src/TypingNeko.Infrastructure.PostgresMigrations/Migrations/`.
- [X] T006 Implement workspace lookup and creation by validated Google `sub` in `src/TypingNeko.Application/Services/GoogleWorkspaceService.cs` and `src/TypingNeko.Application/Contracts/AppContracts.cs`.

## Phase 3: User Story 1 - Google Sign-In and Private Workspace (Priority: P1)

**Goal**: Any Google account can sign in and use a private TypingNeko workspace; anonymous and cross-user access is denied.

**Independent Test**: Sign in as two Google identities, verify each gets a separate workspace, attempt cross-workspace reads/updates, and confirm a signed-out request cannot view learner data.

- [X] T007 [P] [US1] Add web integration tests for unauthenticated challenges, successful Google session creation, sign-out, and protected routes in `tests/TypingNeko.App.Tests/GoogleAuthenticationTests.cs`.
- [X] T008 [P] [US1] Add cross-workspace route and service isolation tests for rooms, vocabulary, sessions, and progress in `tests/TypingNeko.App.Tests/WorkspaceIsolationTests.cs`.
- [X] T009 [US1] Configure Google OIDC authorization-code authentication, secure application cookies, default authenticated-user authorization, callback/error allowances, and sign-out endpoints in `src/TypingNeko.App/Program.cs`.
- [X] T010 [US1] Add sign-in/sign-out controls and authenticated identity display to `src/TypingNeko.App/Components/Layout/NavMenu.razor` and `src/TypingNeko.App/Components/Layout/MainLayout.razor`, and add sign-in/error pages in `src/TypingNeko.App/Components/Pages/SignIn.razor` and `src/TypingNeko.App/Components/Pages/SignInError.razor`.
- [X] T011 [US1] Resolve the active workspace from the authenticated Google principal for application routes, remove caller-selected `learnerId` inputs, and enforce default authorization for data endpoints in `src/TypingNeko.App/Program.cs`.
- [X] T012 [US1] Replace the fixed learner ID with the authenticated workspace in `src/TypingNeko.App/Components/Pages/Home.razor`, `src/TypingNeko.App/Components/Pages/Vocabulary.razor`, `src/TypingNeko.App/Components/Pages/TypingTest.razor`, and `src/TypingNeko.App/Components/Pages/Progress.razor`.
- [X] T013 [US1] Complete the legacy workspace claim flow so only the verified Google identity matching `Google:LegacyDataOwnerEmail` can bind old data, and document bootstrap/removal steps in `src/TypingNeko.Application/Services/GoogleWorkspaceService.cs` and `README.md`.

## Phase 4: User Story 2 - Connect and Manage a Hypothesis Account (Priority: P1)

**Goal**: Each signed-in learner can connect, replace, and disconnect their own Hypothesis key without exposing it or affecting another workspace.

**Independent Test**: Connect a valid key, reject an invalid replacement while retaining the old connection, disconnect, and verify that no Hypothesis request occurs while local history remains available.

- [X] T014 [P] [US2] Add tests for valid/invalid connect, verify-before-replace, disconnect, and per-workspace credential isolation in `tests/TypingNeko.Application.Tests/HypothesisAccountTests.cs`.
- [X] T015 [P] [US2] Add tests proving Hypothesis credentials are never rendered by the settings component in `tests/TypingNeko.App.Tests/SettingsTests.cs`.
- [X] T016 [US2] Add protected credential and connection timestamps to `HypothesisConnection`, update EF mapping, and add matching SQLite/PostgreSQL migrations and snapshots in `src/TypingNeko.Domain/Entities/HypothesisConnection.cs`, `src/TypingNeko.Infrastructure/Persistence/TypingNekoDbContext.cs`, `src/TypingNeko.Infrastructure/Persistence/Migrations/`, and `src/TypingNeko.Infrastructure.PostgresMigrations/Migrations/`.
- [X] T017 [US2] Configure persistent ASP.NET Core Data Protection keys and deployment key-protection settings in `src/TypingNeko.App/Program.cs` and document durable key-ring requirements in `README.md`.
- [X] T018 [US2] Change `HypothesisApiClient` to attach bearer credentials per request rather than mutating shared default headers, and cover request isolation in `src/TypingNeko.Infrastructure/Hypothesis/HypothesisApiClient.cs` and `tests/TypingNeko.Application.Tests/HypothesisApiClientTests.cs`.
- [X] T019 [US2] Implement per-workspace credential verification, protected storage, safe replacement, status, disconnect, and reconnect-required behavior in `src/TypingNeko.Application/Services/HypothesisAccountService.cs` and `src/TypingNeko.Application/Contracts/AppContracts.cs`.
- [X] T020 [US2] Update room listing/sync to obtain the signed-in learner's active credential and stop using global `Hypothesis:ApiToken` configuration in `src/TypingNeko.Application/Services/HypothesisSyncService.cs` and `src/TypingNeko.App/Program.cs`.
- [X] T021 [US2] Build the Settings connection panel for credential entry, verification status, replacement, disconnect confirmation, safe errors, and input clearing in `src/TypingNeko.App/Components/Pages/Settings.razor`.

## Phase 5: User Story 3 - Manage Vocabulary Tags (Priority: P1)

**Goal**: Each learner can add, edit, and delete their own tags, including deleting the final tag without it being re-seeded.

**Independent Test**: Add, rename, and delete tags; reject blank, overlong, and case-insensitive duplicate labels; restart after deleting all tags and verify the list remains empty.

- [X] T022 [P] [US3] Add tag-service tests for default initialization, explicit empty settings, add/edit/delete, trimming, length limits, and duplicate rejection in `tests/TypingNeko.Application.Tests/VocabularyTagServiceTests.cs`.
- [X] T023 [US3] Persist nullable per-workspace `VocabularyTagsJson`, preserving null-versus-empty semantics, and add SQLite/PostgreSQL schema migrations and snapshots in `src/TypingNeko.Domain/Entities/Learner.cs`, `src/TypingNeko.Infrastructure/Persistence/TypingNekoDbContext.cs`, `src/TypingNeko.Infrastructure/Persistence/Migrations/`, and `src/TypingNeko.Infrastructure.PostgresMigrations/Migrations/`.
- [X] T024 [US3] Implement workspace-scoped tag listing, one-time `vocab` initialization, normalized validation, and add/edit/delete operations in `src/TypingNeko.Application/Services/VocabularyTagService.cs` and `src/TypingNeko.Application/Contracts/AppContracts.cs`.
- [X] T025 [US3] Add tag list, add, edit, delete, empty-state, and validation feedback to `src/TypingNeko.App/Components/Pages/Settings.razor`.
- [X] T026 [US3] Verify two authenticated workspaces retain independent tags and that deleting one user's tags cannot modify another user's settings in `tests/TypingNeko.Application.Tests/VocabularyTagServiceTests.cs`.

## Phase 6: User Story 4 - Sync and Practice with Configured Tags (Priority: P2)

**Goal**: Sync a chosen room using the signed-in learner's tags, and practice only eligible vocabulary in that learner's workspace.

**Independent Test**: Configure mixed-case tags, sync a room containing matching and nonmatching annotations, verify one copy of matching vocabulary, then force an incomplete page and confirm the last successful room data remains unchanged.

- [X] T027 [P] [US4] Add room-sync tests for mixed-case tag matches, multiple configured tags, annotation/word deduplication, full pagination, empty tag lists, and incomplete-page preservation in `tests/TypingNeko.Application.Tests/VocabularyTagSyncTests.cs`.
- [X] T028 [P] [US4] Add practice ownership tests proving a learner cannot start a session using another workspace's vocabulary IDs in `tests/TypingNeko.Application.Tests/PracticeSessionTests.cs`.
- [X] T029 [US4] Update `HypothesisApiClient.SearchAsync` to retrieve all annotations for one selected room without the hard-coded `vocab` filter and to fail on incomplete pagination in `src/TypingNeko.Infrastructure/Hypothesis/HypothesisApiClient.cs`.
- [X] T030 [US4] Update room synchronization to apply the authenticated learner's configured tags locally, deduplicate matching annotations/normalized words, and reconcile only after complete retrieval in `src/TypingNeko.Application/Services/HypothesisSyncService.cs`.
- [X] T031 [US4] Enforce learner ownership for practice start, attempt submission, progress, and history operations in `src/TypingNeko.Application/Services/PracticeSessionService.cs`, `src/TypingNeko.Application/Services/PracticeProgressService.cs`, and `src/TypingNeko.App/Program.cs`.
- [X] T032 [US4] Remove fixed `vocab` empty-state instructions and use the authenticated workspace's local vocabulary/connection state in `src/TypingNeko.App/Components/Pages/Home.razor`, `src/TypingNeko.App/Components/Pages/Vocabulary.razor`, and `src/TypingNeko.App/Components/Pages/TypingTest.razor`.
- [X] T033 [US4] Add component coverage for the post-login connection prompt, selected-room sync feedback, and configured-tag empty states in `tests/TypingNeko.App.Tests/ComponentsTests.cs` and `tests/TypingNeko.App.Tests/SettingsTests.cs`.

## Phase 7: Polish and Cross-Cutting Validation

- [X] T034 [P] Audit all mapped pages and endpoints for accidental anonymous access or caller-controlled learner IDs, and add regression coverage in `src/TypingNeko.App/Program.cs` and `tests/TypingNeko.App.Tests/GoogleAuthenticationTests.cs`.
- [X] T035 [P] Verify SQLite upgrade preserves legacy learner data and verify PostgreSQL migration metadata/model parity in `tests/TypingNeko.Application.Tests/DatabaseMigrationTests.cs` and `src/TypingNeko.Infrastructure.PostgresMigrations/Migrations/TypingNekoDbContextModelSnapshot.cs`.
- [X] T036 Update public deployment instructions for Google OAuth client setup, redirect URIs, per-user Hypothesis connection, legacy owner bootstrap, and protected Data Protection keys in `README.md`.
- [X] T037 Run the full solution test suite and complete the public sign-in → Hypothesis connection → practice scenarios in `specs/003-hypothesis-api-tag-management/quickstart.md`.

## Dependencies

- Setup tasks T001–T002 precede all implementation and integration testing.
- Foundational identity tasks T003–T006 precede User Story 1 and every later story.
- User Story 1 (T007–T013) must complete before User Stories 2, 3, or 4 because every later feature requires an authenticated, isolated workspace.
- User Stories 2 and 3 may proceed independently after User Story 1; User Story 4 depends on both because sync consumes the user's credential and configured tags.
- Polish tasks run after all user-story phases. T037 is the final release validation.

## Parallel Execution Examples

- **Setup**: T001 and T002 touch separate project files and can run in parallel.
- **Foundational tests**: T003 and T004 touch separate test files and can be authored in parallel before T005–T006.
- **User Story 1 tests**: T007 and T008 touch separate test files and can run in parallel; implementation starts after their contracts are captured.
- **After User Story 1**: User Story 2 credential work and User Story 3 tag work can proceed in parallel, provided shared settings-page edits to `Settings.razor` are coordinated sequentially (T021 before T025).
- **User Story 4 tests**: T027 and T028 touch separate test files and can be authored in parallel.
- **Polish**: T034 and T035 touch different test/metadata concerns and can run in parallel; T036 and T037 follow after implementation stabilizes.

## Implementation Strategy

1. Complete setup and foundational identity/data ownership first; do not expose the public app until Google authentication and cross-user boundaries pass.
2. Deliver User Story 1 as the first independently testable increment: Google sign-in, one workspace per stable Google subject, protected routes, and safe legacy-data binding.
3. Implement Hypothesis connection (User Story 2) and tag management (User Story 3) as separate increments. After each, validate per-user isolation.
4. Implement configured-tag room sync and practice ownership (User Story 4) only after both connection and tag settings are available.
5. Run migration, security, full-suite, and manual browser validation before public release.

## Independent Test Criteria by Story

- **US1**: Anonymous access is challenged/denied; two Google subjects receive different workspaces; a user cannot access another workspace; only the designated Google identity can claim legacy data; sign-out removes the local session.
- **US2**: Valid credentials connect; invalid replacement retains the previous key; disconnect stops Hypothesis requests; no plaintext credential appears in UI or logs; other users' credentials remain unchanged.
- **US3**: Each user starts with `vocab`; labels validate and persist per workspace; edits/deletes affect only later syncs; an intentionally empty list stays empty after restart.
- **US4**: Configured tags match case-insensitively; sync deduplicates entries and isolates by room/user; incomplete paging preserves prior imports; practice rejects another user's entries.
