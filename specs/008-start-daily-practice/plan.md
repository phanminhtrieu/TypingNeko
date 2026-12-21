# Implementation Plan: Start Daily Practice

**Branch**: `008-start-daily-practice` | **Date**: 2026-12-21 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `specs/008-start-daily-practice/spec.md`

## Summary

Replace the home-screen hero panel with the centered `wwwroot/images/start-no-background.svg` artwork as an accessible link to `/daily`. Keep the existing room-selection UI but change the post-selection transition: immediately start today's practice when the selected room has a section today; otherwise open that room's existing schedule with today selected. Retain the current no-rooms empty state, room cards, room-based Practice links, refresh behavior, and all existing daily date/session rules. The artwork already resides in the app's static asset tree and is included through standard publish/container builds.

## Technical Context

**Language/Version**: C# / .NET 10 (`net10.0`)

**Primary Dependencies**: ASP.NET Core Blazor Interactive Server; existing app static assets; bUnit 2.15.2 and xUnit for App UI tests

**Storage**: No new storage; existing room and Daily Practice data only

**Testing**: `tests/TypingNeko.App.Tests`; solution build; focused daily-practice service/component regression coverage; manual browser and publish/container asset verification

**Target Platform**: Authenticated web application; supported desktop and mobile browsers

**Project Type**: ASP.NET Core web application in a layered .NET solution

**Performance Goals**: No new performance target; home entry and existing room choices must remain responsive.

**Constraints**: Use the existing no-background SVG under the app's `wwwroot/images` directory; do not generate or copy another artwork file. Preserve existing routes, room-practice behavior, local date boundaries, room isolation, and session lifecycle; auto-start only if today's selected-room section exists. Maintain the SVG's aspect ratio.

**Scale/Scope**: One home-screen panel and the post-room-choice transition on `/daily`; reuse existing daily schedule and session behavior; no new data model or public API.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

The checked-in constitution contains only unfilled template placeholders and defines no enforceable project-specific principles or gates. No constitution violations are identified. The plan applies the feature's explicit constraints: preserve existing room-based practice and daily scheduling rules, reuse the existing room-selection and session operations, keep data and API boundaries unchanged, and validate both branches of the new transition with focused automated and end-to-end checks.

## Project Structure

### Documentation (this feature)

```text
specs/008-start-daily-practice/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   └── home-daily-entry.md
└── tasks.md              # Generated separately by /speckit.tasks
```

### Source Code (repository root)

```text
src/TypingNeko.App/
├── Components/Pages/Home.razor              # Centered accessible home start link
├── Components/Pages/DailyPractice.razor     # Auto-start today's section or retain schedule
└── wwwroot/                                 # Existing SVG static asset and responsive styles

tests/TypingNeko.App.Tests/
├── ComponentsTests.cs                       # Home entry and preservation assertions
└── DailyPracticeRoomSelectionTests.cs       # Room-selection and empty-state assertions
tests/TypingNeko.Application.Tests/
└── DailyPracticeTests.cs                     # Existing room/date session behavior regressions
```

**Structure Decision**: Keep the change in the existing Blazor app and its App test project. Use the existing no-background SVG in `wwwroot/images`, which is already included by the app's static web asset pipeline; no new project, service, persistence, or Docker customization is needed.

**Task Artifact Note**: `tasks.md` has been regenerated after clarification and now includes both the immediate-start and no-section schedule-fallback paths in US2.

## Complexity Tracking

No constitution violations or additional architectural complexity are introduced.

## Phase 0: Research

Research decisions and verified current-project constraints are recorded in [research.md](research.md). In summary, reuse `/daily` without a room identifier; after room selection start today's session only when that room has a section for today, otherwise open the room schedule with today selected; use the existing room-scoped daily service/session behavior; reference the existing app-local static asset through the app asset helper; and preserve other dashboard pathways.

## Phase 1: Design & Contracts

- [data-model.md](data-model.md): confirms that the feature introduces no persistence and reuses Practice Room data.
- [contracts/home-daily-entry.md](contracts/home-daily-entry.md): defines the accessible home entry and selected-room immediate-start/schedule-fallback flow.
- [quickstart.md](quickstart.md): provides automated and manual validation scenarios.

### Constitution Check (post-design)

Pass: the design adds no persistence, API, or project; reuses existing room, schedule, and session operations; preserves room-practice paths and daily eligibility rules; and includes a static asset packaging check for publish/container output. No project-specific constitution gates are defined in the checked-in placeholder constitution.

**Agent Context**: No agent-context update script or generated agent-context file exists in this checkout, so no context refresh was applicable.
