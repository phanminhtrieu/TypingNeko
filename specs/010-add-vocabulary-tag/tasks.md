# Tasks: Add Vocabulary Tag

**Input**: Design documents from `/specs/010-add-vocabulary-tag/`

**Prerequisites**: plan.md (required), spec.md (required), research.md, data-model.md, contracts/

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Establish the existing feature baseline before UI changes

- [X] T001 Verify the Settings tag workflow and baseline build in `src/TypingNeko.App/Components/Pages/Settings.razor` and `tests/TypingNeko.App.Tests/SettingsTests.cs`
- [X] T002 Verify existing tag validation coverage in `src/TypingNeko.Application/Services/VocabularyTagService.cs` and `tests/TypingNeko.Application.Tests/VocabularyTagServiceTests.cs`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Confirm the existing service and persistence contract is sufficient; no schema or API work is required

**⚠️ CRITICAL**: No user story implementation should alter the existing tag API or data model

- [X] T003 Confirm `POST /api/vocabulary-tags` is protected and remains the only add path in `src/TypingNeko.App/Program.cs`
- [X] T004 [P] Confirm the learner-owned tag JSON contract and existing validation remain intact in `src/TypingNeko.Application/Services/VocabularyTagService.cs`

**Checkpoint**: Existing add endpoint and persistence behavior are ready for localized Settings UI changes

---

## Phase 3: User Story 1 - Add a Vocabulary Tag (Priority: P1) 🎯 MVP

**Goal**: A learner can enter a valid tag and add it persistently through the Settings form

**Independent Test**: Type `chess` in `#new-vocabulary-tag`, submit it, verify it appears once and remains after reloading Settings

### Tests for User Story 1

- [X] T005 [P] [US1] Add a bUnit test for immediate add-button availability while typing in `tests/TypingNeko.App.Tests/SettingsTests.cs`
- [X] T006 [P] [US1] Add a bUnit test for successful tag addition, field clearing, and persisted list refresh in `tests/TypingNeko.App.Tests/SettingsTests.cs`

### Implementation for User Story 1

- [X] T007 [US1] Bind `newTag` with the `oninput` event in `src/TypingNeko.App/Components/Pages/Settings.razor`
- [X] T008 [US1] Update the add-tag form so it disables submission while busy and preserves clear success feedback in `src/TypingNeko.App/Components/Pages/Settings.razor`
- [X] T009 [US1] Clear `newTag` only after a successful add and refresh the displayed tag list in `src/TypingNeko.App/Components/Pages/Settings.razor`

**Checkpoint**: User Story 1 is independently testable and delivers the MVP add-tag flow

---

## Phase 4: User Story 2 - Submit the Tag from the Keyboard (Priority: P2)

**Goal**: Enter submits exactly one valid tag without requiring the field to lose focus

**Independent Test**: With a valid tag in `#new-vocabulary-tag`, press Enter repeatedly during submission and verify exactly one tag is created

### Tests for User Story 2

- [X] T010 [P] [US2] Add a bUnit keyboard-submission test that verifies Enter adds the current tag once in `tests/TypingNeko.App.Tests/SettingsTests.cs`
- [X] T011 [P] [US2] Add a repeated-submission test that verifies only one add mutation occurs while busy in `tests/TypingNeko.App.Tests/SettingsTests.cs`

### Implementation for User Story 2

- [X] T012 [US2] Add a busy guard to `AddTagAsync` so repeated or concurrent add submissions are ignored in `src/TypingNeko.App/Components/Pages/Settings.razor`
- [X] T013 [US2] Ensure the add form remains a native submit form and Enter triggers the existing `AddTagAsync` handler in `src/TypingNeko.App/Components/Pages/Settings.razor`
- [X] T014 [US2] Surface pending state in the tag add button and disable other tag mutations while the add operation is pending in `src/TypingNeko.App/Components/Pages/Settings.razor`

**Checkpoint**: User Stories 1 and 2 both work; keyboard and button submission add exactly one tag

---

## Phase 5: User Story 3 - Keep Validation Clear (Priority: P3)

**Goal**: Invalid or failed additions preserve the existing tag list and explain the problem

**Independent Test**: Attempt blank, duplicate, and over-length names and verify the list is unchanged with a visible error

### Tests for User Story 3

- [X] T015 [P] [US3] Add a bUnit test for blank and duplicate add validation in `tests/TypingNeko.App.Tests/SettingsTests.cs`
- [X] T016 [P] [US3] Add a bUnit test for the 100-character limit and preserved tag list in `tests/TypingNeko.App.Tests/SettingsTests.cs`
- [X] T017 [P] [US3] Add or update application service tests for trimming, duplicate normalization, and failed mutations in `tests/TypingNeko.Application.Tests/VocabularyTagServiceTests.cs`

### Implementation for User Story 3

- [X] T018 [US3] Preserve `newTag` and the existing tag list when `VocabularyTagService.AddAsync` throws validation or mutation errors in `src/TypingNeko.App/Components/Pages/Settings.razor`
- [X] T019 [US3] Render clear required, duplicate, length, and request-failure messages in the existing Settings status region in `src/TypingNeko.App/Components/Pages/Settings.razor`
- [X] T020 [US3] Keep blank and whitespace-only submissions disabled or rejected in `src/TypingNeko.App/Components/Pages/Settings.razor`

**Checkpoint**: All three user stories are complete and independently testable

---

## Phase 6: Polish & Cross-Cutting Concerns

**Purpose**: Final validation and repository consistency

- [X] T021 [P] Run the Settings bUnit test project and fix any feature-related failures in `tests/TypingNeko.App.Tests/TypingNeko.App.Tests.csproj`
- [X] T022 [P] Run the vocabulary-tag application test project and fix any feature-related failures in `tests/TypingNeko.Application.Tests/TypingNeko.Application.Tests.csproj`
- [X] T023 Run the manual success, keyboard, and validation scenarios in `specs/010-add-vocabulary-tag/quickstart.md`
- [X] T024 Run `git diff --check` and verify all changed files remain localized to the add-tag feature

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies; starts immediately
- **Foundational (Phase 2)**: Depends on Setup completion; blocks all user story work
- **User Stories (Phase 3+)**: Depend on Foundational completion; then proceed in priority order P1 → P2 → P3
- **Polish (Phase 6)**: Depends on all three user stories being complete

### User Story Dependencies

- **User Story 1 (P1)**: Can start after Phase 2; independent MVP
- **User Story 2 (P2)**: Integrates with the US1 add form but is independently testable
- **User Story 3 (P3)**: Integrates with US1/US2 service calls but is independently testable

### Within Each User Story

- Tests are written before implementation and must fail before their corresponding implementation exists
- Component binding and submit behavior precede integration validation
- Each story reaches its checkpoint before the next priority begins

## Parallel Opportunities

- T005 and T006 can run together as independent bUnit test additions in the same test file
- T010 and T011 can be written together after the US1 component behavior exists
- T015, T016, and T017 can run in parallel across app and application test files
- T021 and T022 can run in parallel as separate test project commands

## Parallel Example: User Story 1

```text
T005: Add immediate add-button availability test in tests/TypingNeko.App.Tests/SettingsTests.cs
T006: Add successful add and field-clear test in tests/TypingNeko.App.Tests/SettingsTests.cs
```

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Complete Phase 1 Setup and Phase 2 Foundational checks
2. Complete Phase 3 User Story 1
3. Stop and validate persistence and immediate field/button behavior
4. Add keyboard submission and validation stories incrementally

### Incremental Delivery

- **Increment 1**: US1 restores successful tag addition
- **Increment 2**: US2 restores Enter submission and repeated-submit protection
- **Increment 3**: US3 ensures validation and failures are clear and non-destructive
