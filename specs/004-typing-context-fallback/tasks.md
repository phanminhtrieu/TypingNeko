# Tasks: Typing Context Fallback

**Input**: Design documents from `specs/004-typing-context-fallback/`

**Prerequisites**: `plan.md`, `spec.md`, `research.md`, `data-model.md`, `contracts/typing-context-ui.md`, `quickstart.md`

**Organization**: Tasks are ordered by shared setup/foundation, then by independently verifiable user story priority. Test tasks are included because the design and acceptance criteria explicitly call for automated validation of the keyboard flow, source extraction, security boundaries, migrations, and UI.

## Phase 1: Setup

**Purpose**: Add only the project dependency and feature scaffolding needed by implementation.

- [X] T001 Add AngleSharp core package to `src/TypingNeko.Infrastructure/TypingNeko.Infrastructure.csproj` for non-executing HTML parsing
- [X] T002 [P] Create source-context test fixture helpers in `tests/TypingNeko.Application.Tests/SourceContextTestFixtures.cs` for controlled HTTP responses, DNS answers, redirects, and HTML pages

## Phase 2: Foundational

**Purpose**: Shared annotation metadata, safe retrieval primitives, and persistence schema required by the user stories. Complete this phase before story work.

- [X] T003 [P] Add Hypothesis quote-selector prefix and suffix fields to `src/TypingNeko.Infrastructure/Hypothesis/HypothesisModels.cs` and preserve them when mapping synced annotations in `src/TypingNeko.Application/Services/HypothesisSyncService.cs`
- [X] T004 [P] Add optional context cache status, sentence, match range, and retrieval timestamp fields to `src/TypingNeko.Domain/Entities/HypothesisAnnotation.cs`
- [X] T005 Configure context cache field lengths, nullability, and conversions in `src/TypingNeko.Infrastructure/Persistence/TypingNekoDbContext.cs`
- [X] T006 Generate the SQLite annotation-context cache migration under `src/TypingNeko.Infrastructure/Persistence/Migrations/`
- [X] T007 Generate the PostgreSQL annotation-context cache migration under `src/TypingNeko.Infrastructure.PostgresMigrations/Migrations/`
- [X] T008 Implement source URI validation and public-address classification in `src/TypingNeko.Infrastructure/Hypothesis/SourceUriPolicy.cs`, rejecting unsupported schemes, user-info, unexpected ports, and non-public IPv4/IPv6 ranges
- [X] T009 Implement a connection-time destination-pinning HTTP handler with automatic redirects disabled in `src/TypingNeko.Infrastructure/Hypothesis/SafeSourceHttpHandler.cs`; enforce validated DNS results at connect time, preserve TLS hostname validation, and prohibit HTTP/3 or proxy paths that bypass destination checks
- [X] T010 Define `ISourcePageProvider` in `src/TypingNeko.Application/Contracts/ISourcePageProvider.cs` and implement bounded source-page retrieval in `src/TypingNeko.Infrastructure/Hypothesis/SourcePageProvider.cs` with per-request deadline, response-header and streamed-body byte limits, HTML content-type validation, no cookies/credentials, and explicit bounded redirect revalidation
- [X] T011 Register the safe URI policy, extractor, and source-page HTTP provider in `src/TypingNeko.App/Program.cs` without changing the existing Hypothesis API client configuration

**Checkpoint**: Shared models, provider migrations, and a constrained source-fetch boundary are available; all stories can build on these contracts.

## Phase 3: User Story 1 - Reveal a Word in Context (Priority: P1) 🎯 MVP

**Goal**: After exact typing completion, preserve green feedback, reveal the source sentence on the first Space/Enter, and advance only on the next Space/Enter; context failure does not block practice.

**Independent Test**: Complete an item correctly, reveal the extracted sentence with the practiced text highlighted, verify the item does not advance, then advance. Verify unavailable context still advances on the following key and practice accuracy is unchanged.

### Tests for User Story 1

- [X] T012 [P] [US1] Test the fixed 20-fixture extraction corpus with at least 19 expected sentence/match-range successes, plus ambiguous quote rejection, UTF-16 ranges, content limits, and script/style exclusion in `tests/TypingNeko.Application.Tests/SourceSentenceExtractorTests.cs`
- [X] T013 [P] [US1] Test source URI policy (HTTP:80/HTTPS:443 only), public IPv4/IPv6 allow/deny cases, 3-hop redirect revalidation, DNS rebinding resistance, 5-second per-source and 15-second aggregate deadlines, 16 KiB headers, 2 MiB body, concurrency caps (8 global/4 per resolution), identity encoding, and non-HTML rejection in `tests/TypingNeko.Application.Tests/SafeSourcePageFetcherTests.cs`
- [X] T014 [P] [US1] Test cache invalidation when URI or quote selectors change, available-result freshness through 7 days, and unavailable-result retry after 15 minutes in `tests/TypingNeko.Application.Tests/AnnotationContextCacheTests.cs`
- [X] T015 [P] [US1] Test typing state transitions for exact completion, first Space/Enter reveal/loading, second mixed Space/Enter advance, phrase-internal spaces, key-repeat suppression, and final item behavior in `tests/TypingNeko.App.Tests/TypingTestKeyboardTests.cs`

### Implementation for User Story 1

- [X] T016 [US1] Implement bounded visible-text and sentence extraction with exact/prefix/suffix disambiguation in `src/TypingNeko.Infrastructure/Hypothesis/SourceSentenceExtractor.cs`
- [X] T017 [US1] Implement learner- and room-scoped annotation context lookup, cache lifecycle, fetch-on-demand, and non-fatal unavailable results in `src/TypingNeko.Application/Services/VocabularyContextService.cs`
- [X] T018 [US1] Add context status/result records and a context collection to application practice contracts in `src/TypingNeko.Application/Contracts/AppContracts.cs`
- [X] T019 [US1] Expose an authorized context-resolution callback from the active practice session in `src/TypingNeko.App/Components/Pages/TypingTest.razor`; validate session, learner, room, and entry ownership before returning context
- [X] T020 [US1] Implement the typing/loading/context-visible/advance state machine in `src/TypingNeko.App/Components/Pages/TypingTest.razor.js`, so the exact first post-completion Space/Enter records the attempt and starts context reveal, preserves the word, and ignores repeated keys until the next advance
- [X] T021 [US1] Add fallback loading, unavailable, sentence, and highlighted-match markup in `src/TypingNeko.App/Components/Pages/TypingTest.razor` using safe text rendering rather than raw HTML
- [X] T022 [US1] Add responsive fallback-card and loading/unavailable state styles in `src/TypingNeko.App/wwwroot/app.css` with focus retention and non-color-only status indication
- [X] T023 [US1] Verify session timing, attempts, and completion behavior across the two-key context flow in `src/TypingNeko.Application/Services/PracticeSessionService.cs` without counting context lookup or source review as an attempt

**Checkpoint**: User Story 1 is independently usable with cached/fetched or unavailable context and the clarified two-key progression.

## Phase 4: User Story 2 - Review Multiple Contexts (Priority: P2)

**Goal**: Show each distinct sentence context associated with the practiced vocabulary item in its own box, deduplicating repeated sentences deterministically.

**Independent Test**: Practice an entry linked to multiple annotation contexts; verify every distinct available sentence is shown separately, duplicates collapse, each card highlights its match, ordering is stable, and the next key advances only once.

### Tests for User Story 2

- [X] T024 [P] [US2] Test same-room/learner context aggregation, normalized vocabulary association, sentence deduplication (Unicode Form C, trim, collapse whitespace, invariant case-insensitive comparison with punctuation significant), canonical URI then annotation-ID ordering, first-safe-source selection, and isolation from other rooms/workspaces in `tests/TypingNeko.Application.Tests/VocabularyContextAggregationTests.cs`
- [X] T025 [P] [US2] Test rendering multiple fallback cards, per-card match highlighting, empty/unavailable context state, and preserved practice item in `tests/TypingNeko.App.Tests/TypingContextCardTests.cs`

### Implementation for User Story 2

- [X] T026 [US2] Aggregate annotation contexts for the selected vocabulary entry within its learner and room scope, deduplicate sentence text using Unicode Form C/trim/whitespace-collapse/invariant case-insensitive comparison with punctuation significant, and order by canonical source URI then annotation ID in `src/TypingNeko.Application/Services/VocabularyContextService.cs`
- [X] T027 [US2] Return independently addressable context records with their own annotation ID, sentence match range, and safe source URI in `src/TypingNeko.Application/Contracts/AppContracts.cs`
- [X] T028 [US2] Render one context card per distinct returned sentence while retaining annotation-specific match and source metadata in `src/TypingNeko.App/Components/Pages/TypingTest.razor`

**Checkpoint**: User Story 2 independently verifies one or many source contexts for a word without changing the US1 keyboard sequence.

## Phase 5: User Story 3 - Open the Source Material (Priority: P2)

**Goal**: Let the learner open the exact source associated with a fallback box, without making unsafe or invalid destinations clickable.

**Independent Test**: Click each of multiple linked boxes and confirm its own associated source opens; verify invalid or missing URIs render as non-clickable context and practice can still advance.

### Tests for User Story 3

- [X] T029 [P] [US3] Test source-link validation for absolute HTTP(S), user-info rejection, invalid ports, and invalid URI values in `tests/TypingNeko.Application.Tests/SafeSourcePageFetcherTests.cs`
- [X] T030 [P] [US3] Test each context card opens its own safe source and invalid/missing sources are not rendered as links in `tests/TypingNeko.App.Tests/TypingContextNavigationTests.cs`

### Implementation for User Story 3

- [X] T031 [US3] Add safe source URI projection for each context card in `src/TypingNeko.Application/Services/VocabularyContextService.cs`, excluding invalid source links without suppressing the sentence
- [X] T032 [US3] Render safe cards as external links with opener isolation and invalid-source cards as non-interactive content in `src/TypingNeko.App/Components/Pages/TypingTest.razor`

**Checkpoint**: User Story 3 adds safe, per-card source navigation while remaining independently verifiable.

## Phase 6: Polish & Cross-Cutting Concerns

**Purpose**: Confirm provider compatibility, security invariants, and complete acceptance scenarios.

- [ ] T033 [P] Verify SQLite migration upgrade preserves existing annotations and defaults uncached contexts to `NotRequested` in `tests/TypingNeko.Application.Tests/DatabaseMigrationTests.cs`
- [ ] T034 [P] Verify PostgreSQL model and migration metadata include all annotation context fields in `tests/TypingNeko.Application.Tests/DatabaseMigrationTests.cs`
- [X] T035 Review page-source retrieval for DNS rebinding, IPv4-mapped IPv6/reserved addresses, 80/443 port policy, at most 3 revalidated redirects, 5-second per-source and 15-second aggregate deadlines, 16 KiB headers, 2 MiB identity-encoded body, 8/4 concurrency caps, proxy bypasses, and timeout enforcement in `src/TypingNeko.Infrastructure/Hypothesis/SafeSourceHttpHandler.cs` and `src/TypingNeko.Infrastructure/Hypothesis/SourcePageProvider.cs`
- [ ] T036 Validate keyboard, multi-context, unavailable-source, safe-link, and unchanged-results scenarios from `specs/004-typing-context-fallback/quickstart.md`
- [ ] T037 Run the full solution test suite with `dotnet test TypingNeko.slnx` and resolve feature-related regressions

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependency on feature code; AngleSharp and test fixture setup can proceed immediately.
- **Foundational (Phase 2)**: Depends on Setup. Establishes annotation selector/cache data, both provider migrations, and the safe outbound-fetch boundary; blocks all user stories.
- **User Story 1 (Phase 3)**: Depends on Phase 2. Delivers the MVP reveal-and-advance loop plus one or more discoverable contexts.
- **User Story 2 (Phase 4)**: Depends on US1's context resolver/DTO/rendering; expands it to multiple annotations and deterministic deduplication.
- **User Story 3 (Phase 5)**: Depends on US1 context cards; uses US2's card-per-context shape when implemented. It can be developed after US1, but final multi-card navigation acceptance depends on US2.
- **Polish (Phase 6)**: Depends on all desired stories. Dual-provider migration validation and the full quickstart are final gates.

### User Story Dependencies

- **US1 (P1)**: Can start after Foundation; primary MVP.
- **US2 (P2)**: Depends on the US1 context lookup and display contracts; independent of source-link interaction.
- **US3 (P2)**: Depends on US1's context card shape; for multiple source links per item, also depends on US2.

### Parallel Opportunities

- Setup T001 and T002 may run in parallel because they touch separate files.
- In Foundation, T003 and T004 may start in parallel; T005 follows T004, and migrations T006/T007 follow the model configuration. Safe-fetch policy/handler/fetcher tasks T008→T009→T010 are sequential; T011 follows their DI registrations.
- US1 tests T012–T015 may be developed in parallel in separate test files. Implementation T016 and the base state-machine tests T015 work on separate files after the shared extractor/contract expectations are agreed; service T017 depends on T016 and cache fields, UI integration T019–T022 builds on T017/T018.
- US2 tests T024 and T025 may run in parallel; service aggregation T026 precedes its contract/UI integration T027–T028.
- US3 tests T029/T030 can run in parallel; T031 precedes the UI link rendering task T032.
- Final migration checks T033/T034 can run in parallel after migrations exist.

## Parallel Example: User Story 1

```text
After Phase 2, implement independently in separate files:
- T012 quote/sentence extraction tests in tests/TypingNeko.Application.Tests/SourceSentenceExtractorTests.cs
- T013 safe-fetch boundary tests in tests/TypingNeko.Application.Tests/SafeSourcePageFetcherTests.cs
- T015 typing keyboard-state tests in tests/TypingNeko.App.Tests/TypingTestKeyboardTests.cs

Then integrate in dependency order: extractor -> context service/contract -> Razor callback -> JS state machine and UI -> styling.
```

## Implementation Strategy

### MVP First (User Story 1)

1. Complete Setup and Foundational phases, including both provider migrations and the safe outbound-fetch boundary.
2. Implement and independently validate User Story 1: exact completion, first Space/Enter reveal, second Space/Enter advance, phrase spaces, and a non-blocking unavailable state.
3. Stop and review the MVP before expanding context collection behavior.

### Incremental Delivery

1. Add User Story 2 to support multiple contexts and stable de-duplication.
2. Add User Story 3 for independently clickable safe source links.
3. Run dual-provider migration checks, security review, quickstart validation, and full test suite.

### Execution Notes

- Every checklist task has a sequential ID, uses `[P]` only where files can proceed independently, carries a story label only within user-story phases, and names concrete file paths.
- Tests are deliberately included because the plan and quickstart require acceptance/security/migration validation; they should be written before the corresponding implementation tasks.
- The constitution in this workspace is an unfilled template; follow the explicit scope/security/data-integrity/testing gates recorded in `plan.md`.
