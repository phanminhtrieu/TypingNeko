# Implementation Plan: Practice Input Focus

**Branch**: `009-practice-input-focus` | **Date**: 2026-12-21 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `specs/009-practice-input-focus/spec.md`

## Summary

Ensure the active typing area receives keyboard input as soon as the first practice word is ready, including daily sessions entered after room selection. Keep the existing JavaScript-managed typing listener and Blazor focus lifecycle; make initial focus consistent for every active session entry path and preserve deliberate focus changes during later updates. No persistence or domain-model changes are required.

## Technical Context

**Language/Version**: C# 14 / .NET 10; JavaScript ES modules supported by the Blazor app.

**Primary Dependencies**: ASP.NET Core Blazor Interactive Server, .NET JS interop, xUnit 2.9.3, bUnit 2.15.2.

**Storage**: No changes; existing practice session persistence remains unchanged.

**Testing**: `dotnet test TypingNeko.slnx`; app component tests use xUnit and bUnit. Browser-level focus/first-keystroke verification is also needed because the keyboard listener and DOM focus are implemented in JavaScript.

**Target Platform**: Existing web app in supported desktop browsers; keyboard interaction and assistive-technology semantics must be retained.

**Project Type**: ASP.NET Core Blazor web application with application/domain/infrastructure projects and xUnit test projects.

**Performance Goals**: Focus is ready by the time the active first word is presented; do not add a visible delay or extra user action.

**Constraints**: Focus only an available active typing target; avoid losing the first keystroke; do not steal focus from a control the learner intentionally selected during an active practice update. Preserve existing route, typing, restart, retry, and completion behavior.

**Scale/Scope**: One practice page and its browser keyboard module; all current paths into `/typing`; no new storage, service, or external interface.

## Constitution Check

The checked-in `.specify/memory/constitution.md` contains only unfilled template placeholders and defines no ratified principles or project-specific gates. No constitution violations can be identified. The plan follows existing project boundaries, adds no project or dependency, and scopes validation to app behavior and browser focus interaction.

**Gate result (before research)**: Pass; no defined constitutional constraints to violate.

## Project Structure

### Documentation (this feature)

```text
specs/009-practice-input-focus/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── checklists/requirements.md
└── tasks.md              # Created by /speckit.tasks
```

No `contracts/` artifact is needed: the feature changes internal UI focus behavior and exposes no external API or cross-system contract.

### Source Code (repository root)

```text
src/TypingNeko.App/Components/Pages/
├── TypingTest.razor       # Practice route, session setup, and Blazor focus lifecycle
└── TypingTest.razor.js    # Browser keyboard listener and word transitions

tests/TypingNeko.App.Tests/
├── ComponentsTests.cs
└── [focused practice-input focus tests, if a test seam is needed]
```

**Structure Decision**: Keep behavior in the existing Blazor practice page and its colocated JS module. Add or extend app tests in the existing app test project; use a browser validation for actual DOM focus and key event delivery.

## Implementation Approach

1. Make the initial-focus request consistent across session initialization paths (regular room and daily session), but only after a non-empty active practice session is mounted and the keyboard handler is attached.
2. Keep focus ownership explicit across word transitions: preserve focus on the typing area when it remains the active interaction; do not refocus after a learner has intentionally moved to another practice control.
3. Keep empty, loading, and completed states out of typing-target focus behavior. Preserve the existing completion-result focus behavior unless implementation review shows it conflicts with the feature acceptance criteria.
4. Validate both the normal dashboard-to-room-selection-to-daily-practice path and direct room/daily entry, plus first-key delivery, next-word continuation, deliberate focus movement, empty state, and completion.

## Constitution Check (Post-Design)

- **Project boundaries**: Pass — reuse the app's existing page and browser module; no new layer or dependency.
- **Data integrity**: Pass — no changes to persisted practice attempts, word selection, or scoring.
- **Testability**: Pass — app tests plus browser-level validation cover DOM focus and key delivery.
- **Simplicity**: Pass — no new service, state store, or navigation model is introduced.

**Gate result (post-design)**: Pass.

## Complexity Tracking

No constitution violations or added architectural complexity.
