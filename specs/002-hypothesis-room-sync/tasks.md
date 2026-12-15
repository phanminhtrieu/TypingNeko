# Tasks: Hypothesis Room Vocabulary Sync

**Input**: [spec.md](./spec.md), [plan.md](./plan.md), [data-model.md](./data-model.md), [contract](./contracts/hypothesis-room-api.md), [quickstart.md](./quickstart.md)

## Phase 1: Setup

- [X] T001 Confirm existing .NET project and test layout in `TypingNeko.slnx`; preserve the current C#/.NET 10 conventions.
- [X] T002 Verify `.gitignore` covers .NET build outputs, local secrets, and SQLite data files; update only if required.

## Phase 2: Foundational Data and Persistence

- [X] T003 Add the `HypothesisRoom` entity and room-specific status fields in `src/TypingNeko.Domain/Entities/HypothesisRoom.cs`.
- [X] T004 Add `GroupId` ownership fields to annotations, vocabulary entries, and practice sessions in `src/TypingNeko.Domain/Entities/HypothesisAnnotation.cs`, `src/TypingNeko.Domain/Entities/VocabularyEntry.cs`, and `src/TypingNeko.Domain/Entities/PracticeEntities.cs`.
- [X] T005 Configure room and room-scoped uniqueness in `src/TypingNeko.Infrastructure/Persistence/TypingNekoDbContext.cs`.
- [X] T006 Add an additive EF Core migration and update the model snapshot in `src/TypingNeko.Infrastructure/Persistence/Migrations/`.
- [X] T007 Implement an idempotent legacy-row backfill to configured or explicit legacy room scope in `src/TypingNeko.App/Program.cs` and a focused application/infrastructure migration test in `tests/TypingNeko.Application.Tests/`.
- [X] T008 Add room list/sync result contracts in `src/TypingNeko.Application/Contracts/AppContracts.cs`.

## Phase 3: User Story 1 - View Joined Hypothesis Rooms (Priority: P1)

**Goal**: Discover authenticated memberships and show every joined room with its own status and vocabulary count on the dashboard.

**Independent test**: Return multiple groups from a fake Hypothesis API and verify the dashboard lists them distinctly; a valid empty membership list and a profile/authentication failure render different states.

- [X] T009 [P] [US1] Add Hypothesis profile and profile-groups response models in `src/TypingNeko.Infrastructure/Hypothesis/HypothesisModels.cs`.
- [X] T010 [P] [US1] Add authenticated profile validation and group-membership retrieval methods in `src/TypingNeko.Infrastructure/Hypothesis/HypothesisApiClient.cs`.
- [X] T011 [US1] Add membership refresh and dashboard room projection service in `src/TypingNeko.Application/Services/HypothesisSyncService.cs` or a dedicated room service under `src/TypingNeko.Application/Services/`.
- [X] T012 [US1] Add room DTO projection including joined state, active vocabulary count, last sync status, and timestamp in `src/TypingNeko.Application/Services/`.
- [X] T013 [US1] Replace the dashboard's single configured-group sync surface with joined-room cards and distinct empty/error states in `src/TypingNeko.App/Components/Pages/Home.razor`.
- [X] T014 [US1] Add deterministic membership success/empty/auth-failure tests in `tests/TypingNeko.Application.Tests/HypothesisSyncTests.cs` and `tests/TypingNeko.App.Tests/ComponentsTests.cs`.

## Phase 4: User Story 2 - Sync One Room (Priority: P1)

**Goal**: Explicitly sync only a selected, currently joined room and isolate updates, counts, and outcomes to that room.

**Independent test**: With two rooms and distinct/same words, sync one room and verify only its entries/status change; test empty and failed sync preserve other room state and last-good data.

- [X] T015 [US2] Add a selected-group sync operation that validates membership, uses only the requested group, and records status on that room in `src/TypingNeko.Application/Services/HypothesisSyncService.cs`.
- [X] T016 [US2] Scope annotation ingestion, deduplication, reactivation, and stale-entry reconciliation by learner and group in `src/TypingNeko.Application/Services/HypothesisSyncService.cs`.
- [X] T017 [US2] Add a one-room sync endpoint and remove or safely constrain the legacy all-room-capable endpoint in `src/TypingNeko.App/Program.cs`.
- [X] T018 [US2] Wire each dashboard card's sync action and room-local progress/error feedback in `src/TypingNeko.App/Components/Pages/Home.razor`.
- [X] T019 [US2] Add database-backed tests for independent room sync, same-word cross-room entries, repeat sync deduplication, empty success, failure preservation, and stale reconciliation in `tests/TypingNeko.Application.Tests/HypothesisRoomSyncTests.cs`.

## Phase 5: User Story 3 - Review and Practice a Chosen Room (Priority: P2)

**Goal**: Keep vocabulary management and typing sessions scoped to the room selected from the dashboard.

**Independent test**: Sync two rooms, open vocabulary/practice for one room, and verify only its entries are available; cross-room entry selection is rejected and session history retains room identity.

- [X] T020 [US3] Add required room filtering to vocabulary search and room ownership checks to entry updates in `src/TypingNeko.Application/Services/VocabularyService.cs`.
- [X] T021 [US3] Add room-context vocabulary route/query handling and show the selected room identity in `src/TypingNeko.App/Components/Pages/Vocabulary.razor`.
- [X] T022 [US3] Require selected group ownership for practice entry selection and persist group ID on new sessions in `src/TypingNeko.Application/Services/PracticeSessionService.cs`.
- [X] T023 [US3] Add room-context practice navigation, filtering, and room-specific empty state in `src/TypingNeko.App/Components/Pages/TypingTest.razor`.
- [X] T024 [US3] Add tests for vocabulary isolation/removal and practice group validation/session attribution in `tests/TypingNeko.Application.Tests/VocabularyTests.cs` and `tests/TypingNeko.Application.Tests/PracticeSessionTests.cs`.

## Phase 6: Polish and Cross-Cutting Validation

- [X] T025 Update endpoint request/response examples and room-scoped behavior in `specs/002-hypothesis-room-sync/contracts/hypothesis-room-api.md` if implementation contracts differ.
- [X] T026 Update run/configuration instructions and room-specific manual scenarios in `README.md` and `specs/002-hypothesis-room-sync/quickstart.md`.
- [X] T027 Run `dotnet test TypingNeko.slnx`, resolve regressions, and verify no build errors across `TypingNeko.slnx`.
- [X] T028 Mark this task list complete only after every required spec scenario is covered and implementation checks pass in `specs/002-hypothesis-room-sync/tasks.md`.

## Dependencies

- Foundational tasks T003–T008 precede all user-story phases.
- User Story 1 (T009–T014) establishes trusted membership discovery before selected-room sync (US2).
- User Story 2 (T015–T019) precedes room-scoped vocabulary and practice (US3).
- User Story 3 (T020–T024) depends on room ownership and scoped sync data.
- Polish tasks T025–T028 follow all feature behavior.

## Parallel Execution Examples

- T009 and T010 can be done in parallel because DTO definitions and HTTP client code are separate files.
- Within T003/T004, entity files can be edited in parallel; T005 requires those models first.
- T020 and T022 can proceed in parallel once foundational room fields exist, but their UI integrations T021/T023 depend on their respective service contracts.

## Implementation Strategy

Deliver in dependency order: preserve and scope persisted data, discover rooms, enable one-room sync, then carry room context into vocabulary and practice. Validate each user story with focused tests before proceeding. No all-room sync action is introduced.
