# Implementation Plan: Add Vocabulary Tag

**Branch**: `dev` | **Date**: 2026-12-21 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `/specs/010-add-vocabulary-tag/spec.md`

## Summary

Fix the Settings add-tag interaction so typing updates the component immediately, Enter submits the form, successful additions clear and refresh the form, and repeated or concurrent submissions are prevented. Reuse the existing authenticated `POST /api/vocabulary-tags` and `VocabularyTagService` behavior; no data-model or synchronization changes are required.

## Technical Context

**Language/Version**: C# on .NET 10 / ASP.NET Core Blazor

**Primary Dependencies**: Blazor Interactive Server, bUnit 2.15.2, Entity Framework Core

**Storage**: Existing learner `VocabularyTagsJson` field; no schema change

**Testing**: bUnit component tests plus existing application and domain test projects

**Target Platform**: Web application served by ASP.NET Core on desktop and mobile browsers

**Project Type**: Existing server-rendered Blazor web application with an authenticated settings page

**Performance Goals**: Tag updates should complete within normal interactive response time and add no perceptible debounce

**Constraints**: Preserve authenticated learner isolation, 100-character tag limit, trimming, and case-insensitive duplicate validation

**Scale/Scope**: One Settings component, its tag update state, and focused component tests

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

The repository constitution contains placeholder principles rather than enforceable project-specific rules. Planning therefore applies existing project conventions:

- Preserve the existing learner workspace and authentication boundary.
- Keep validation and persistence in `VocabularyTagService`.
- Use focused tests for the observable UI behavior.
- Make the smallest change that fixes add-tag interaction without redesigning tag management.

**Initial gate**: Pass — no architecture or schema violation is identified.

**Post-design gate**: Pass — design adds no schema, API, dependency, or architectural changes. Existing service validation and learner isolation are retained, and the implementation remains localized to the Settings component plus focused tests.

## Project Structure

### Documentation (this feature)

```text
specs/010-add-vocabulary-tag/
├── spec.md
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   └── vocabulary-tags.md
└── checklists/
    └── requirements.md
```

### Source Code (repository root)

```text
src/TypingNeko.App/Components/Pages/Settings.razor
src/TypingNeko.Application/Services/VocabularyTagService.cs
tests/TypingNeko.App.Tests/SettingsTests.cs
tests/TypingNeko.Application.Tests/VocabularyTagServiceTests.cs
```

**Structure Decision**: Keep the fix within the existing Settings component and existing vocabulary-tag service. Add or update bUnit tests in the application test project; no new service, project, database, or route is needed.

## Complexity Tracking

No constitution violations or added architectural complexity are expected.
