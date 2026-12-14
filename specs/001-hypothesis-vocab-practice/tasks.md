# Tasks: Hypothesis Vocabulary Typing Practice

**Input**: Design documents from `specs/001-hypothesis-vocab-practice/`
**Prerequisites**: plan.md, spec.md, data-model.md, contracts/, research.md, quickstart.md

## Phase 1: Setup (Shared Infrastructure)

- [X] T001 Create the .NET solution `TypingNeko.slnx` from the workspace root.
- [X] T002 Create Blazor Server project `src/TypingNeko.App/TypingNeko.App.csproj` targeting .NET 10.
- [X] T003 [P] Create domain library project `src/TypingNeko.Domain/TypingNeko.Domain.csproj` targeting .NET 10.
- [X] T004 [P] Create application library project `src/TypingNeko.Application/TypingNeko.Application.csproj` targeting .NET 10.
- [X] T005 [P] Create infrastructure library project `src/TypingNeko.Infrastructure/TypingNeko.Infrastructure.csproj` targeting .NET 10.
- [X] T006 Add project references among App, Application, Domain, and Infrastructure projects.
- [X] T007 [P] Create test projects under `tests/TypingNeko.Domain.Tests/`, `tests/TypingNeko.Application.Tests/`, and `tests/TypingNeko.App.Tests/`.
- [X] T008 Configure EF Core SQLite, HTTP, test, and bUnit dependencies.

## Phase 2: Foundational (Blocking Prerequisites)

- [X] T009 Define all domain entities in `src/TypingNeko.Domain/Entities/`.
- [X] T010 [P] Define synchronization, session, and attempt enums in `src/TypingNeko.Domain/Enums/FeatureEnums.cs`.
- [X] T011 [P] Implement normalization and character comparison in `src/TypingNeko.Domain/Services/TypingRules.cs`.
- [X] T012 Create EF Core mappings in `src/TypingNeko.Infrastructure/Persistence/TypingNekoDbContext.cs`.
- [X] T013 [P] Configure SQLite and database startup in `src/TypingNeko.App/Program.cs`.
- [X] T014 Create the initial EF Core migration in `src/TypingNeko.Infrastructure/Persistence/Migrations/`.
- [X] T015 [P] Configure the local learner and server-side Hypothesis token setting in `src/TypingNeko.App/`.
- [X] T016 [P] Configure the typed Hypothesis HTTP client in `src/TypingNeko.Infrastructure/Hypothesis/`.
- [X] T017 Define application DTOs in `src/TypingNeko.Application/Contracts/AppContracts.cs`.
- [X] T018 [P] Register persistence, application, and HTTP services in `src/TypingNeko.App/Program.cs`.
- [X] T019 [P] Add domain tests in `tests/TypingNeko.Domain.Tests/TypingRulesTests.cs`.

**Checkpoint**: Solution builds and shared persistence/domain rules are available.

## Phase 3: User Story 1 - Practice a Tagged Vocabulary Word (Priority: P1)

**Goal**: Sync a tagged Hypothesis highlight and complete a character-checked typing attempt.

**Independent Test**: Sync a tagged word, select it, submit attempts, and receive a session result.

- [X] T020 [P] [US1] Add Hypothesis mapping tests in `tests/TypingNeko.Application.Tests/HypothesisSyncTests.cs`.
- [X] T021 [P] [US1] Add character and retry tests in `tests/TypingNeko.Domain.Tests/TypingRulesTests.cs`.
- [X] T022 [P] [US1] Add application component coverage in `tests/TypingNeko.App.Tests/ComponentsTests.cs`.
- [X] T023 [US1] Implement Hypothesis search and annotation models in `src/TypingNeko.Infrastructure/Hypothesis/`.
- [X] T024 [US1] Implement annotation mapping in `src/TypingNeko.Application/Services/HypothesisSyncService.cs`.
- [X] T025 [US1] Implement deduplication and annotation source tracking in `src/TypingNeko.Application/Services/HypothesisSyncService.cs`.
- [X] T026 [US1] Implement Hypothesis sync endpoint and service in `src/TypingNeko.App/Program.cs` and `src/TypingNeko.Application/Services/HypothesisSyncService.cs`.
- [X] T027 [P] [US1] Create sync status and dashboard UI in `src/TypingNeko.App/Components/Pages/Home.razor`.
- [X] T028 [US1] Implement session start and vocabulary selection in `src/TypingNeko.Application/Services/PracticeSessionService.cs`.
- [X] T029 [US1] Implement character comparison and retries in `src/TypingNeko.Application/Services/PracticeSessionService.cs`.
- [X] T030 [US1] Implement the typing test page in `src/TypingNeko.App/Components/Pages/TypingTest.razor`.
- [X] T031 [US1] Implement session summary in `src/TypingNeko.Application/Services/PracticeSessionService.cs` and `src/TypingNeko.App/Components/Pages/TypingTest.razor`.
- [X] T032 [US1] Persist sessions and attempts with EF Core entities and repositories in `src/TypingNeko.Infrastructure/Persistence/`.
- [X] T033 [US1] Wire dashboard, typing, and navigation routes in `src/TypingNeko.App/Components/`.

**Checkpoint**: User Story 1 is implemented and independently usable.

## Phase 4: User Story 2 - Review and Choose Vocabulary (Priority: P2)

**Goal**: Search, remove, and select imported vocabulary entries.

**Independent Test**: Search and remove entries, then start practice with remaining entries.

- [X] T034 [P] [US2] Add vocabulary management tests in `tests/TypingNeko.Application.Tests/VocabularyTests.cs`.
- [X] T035 [P] [US2] Add application component coverage in `tests/TypingNeko.App.Tests/ComponentsTests.cs`.
- [X] T036 [US2] Implement searchable vocabulary queries in `src/TypingNeko.Application/Services/VocabularyService.cs`.
- [X] T037 [US2] Implement vocabulary service and endpoints in `src/TypingNeko.Application/Services/VocabularyService.cs` and `src/TypingNeko.App/Program.cs`.
- [X] T038 [US2] Implement remove/include/active state operations in `src/TypingNeko.Application/Services/VocabularyService.cs`.
- [X] T039 [US2] Create the vocabulary page in `src/TypingNeko.App/Components/Pages/Vocabulary.razor`.
- [X] T040 [US2] Add source details and empty-state guidance to `src/TypingNeko.App/Components/Pages/Vocabulary.razor`.
- [X] T041 [US2] Preserve historical attempts by keeping removed entries referenced in `src/TypingNeko.Domain/Entities/PracticeEntities.cs` and EF mappings.
- [X] T042 [US2] Prevent sessions with no active entries in `src/TypingNeko.Application/Services/PracticeSessionService.cs`.

**Checkpoint**: User Story 2 is implemented independently.

## Phase 5: User Story 3 - Track Typing Practice Progress (Priority: P3)

**Goal**: Persist session history and display aggregate progress.

**Independent Test**: Complete a session and review accuracy, words, and elapsed time afterward.

- [X] T043 [P] [US3] Add progress aggregation support in `src/TypingNeko.Application/Services/PracticeProgressService.cs`.
- [X] T044 [P] [US3] Add application component coverage in `tests/TypingNeko.App.Tests/ComponentsTests.cs`.
- [X] T045 [US3] Implement server-side session aggregation in `src/TypingNeko.Application/Services/PracticeSessionService.cs`.
- [X] T046 [US3] Implement progress access in `src/TypingNeko.Application/Services/PracticeProgressService.cs`.
- [X] T047 [US3] Persist completed sessions and attempts in `src/TypingNeko.Infrastructure/Persistence/TypingNekoDbContext.cs`.
- [X] T048 [US3] Implement per-word/latest progress calculations in `src/TypingNeko.Application/Services/PracticeProgressService.cs`.
- [X] T049 [US3] Create the progress page in `src/TypingNeko.App/Components/Pages/Progress.razor`.
- [X] T050 [US3] Display session accuracy, word totals, and elapsed time in `src/TypingNeko.App/Components/Pages/Progress.razor`.

**Checkpoint**: User Story 3 is implemented with persisted progress.

## Phase 6: Polish and Cross-Cutting Concerns

- [X] T051 [P] Improve responsive typography and accessibility in `src/TypingNeko.App/wwwroot/app.css` and Razor components.
- [X] T052 [P] Keep the Hypothesis token in server configuration and document user-secrets setup in `README.md`.
- [X] T053 [P] Add Hypothesis timeout and error handling in `src/TypingNeko.Infrastructure/Hypothesis/HypothesisApiClient.cs` and sync service.
- [X] T054 [P] Add UI and service validation for empty and failed states.
- [X] T055 Run end-to-end validation documentation in `specs/001-hypothesis-vocab-practice/quickstart.md`.
- [X] T056 Document setup and run instructions in `README.md`.
- [X] T057 [P] Run the full solution test suite and confirm 9 tests pass.

## Dependencies and Story Completion Order

1. Setup and foundational phases complete first.
2. US1 provides the MVP sync-and-typing loop.
3. US2 adds vocabulary management.
4. US3 adds progress history and summary views.

## Implementation Strategy

- MVP scope: Phases 1–3.
- Increment 2: Phase 4 vocabulary management.
- Increment 3: Phase 5 progress history.
- Validation: Build and test the complete solution, then run the app locally.

## Format Validation

All tasks use sequential IDs and checklist format. User-story tasks include `[US1]`, `[US2]`, or `[US3]`; parallel tasks include `[P]`; setup and polish tasks omit story labels.
