# Implementation Plan: Daily Practice Tag Filter

**Branch**: `011-daily-practice-tag-filter` | **Date**: 2026-12-21 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `specs/011-daily-practice-tag-filter/spec.md`

## Summary

After selecting a Daily Practice room, let the learner choose a subset of configured vocabulary tags in an accessible popup. Apply that set consistently to date availability, sections, and practice. Use a canonical selected-set identity as part of daily assignment identity so each distinct set has independent section snapshots and progress; preserve old assignments as legacy all-tags sections. Keep room sync and configured tags unchanged.

## Technical Context

**Language/Version**: C# / .NET 10 (existing solution target)

**Primary Dependencies**: ASP.NET Core Blazor Interactive Server, Entity Framework Core, existing application/domain services

**Storage**: Existing EF Core relational stores: SQLite runtime migrations and PostgreSQL migration project

**Testing**: `dotnet test`; focused suites in `tests/TypingNeko.Application.Tests` and `tests/TypingNeko.App.Tests`

**Target Platform**: Authenticated web application, server-rendered interactive Blazor UI

**Project Type**: Multi-project .NET web application

**Performance Goals**: Tag chooser and selection must respond within normal interactive UI latency; no new throughput target is required.

**Constraints**: Preserve configured tags and room sync behavior; keep learner scoping; preserve immutable historical assignment/session data; maintain SQLite and PostgreSQL schema parity; carry filter through schedule and typing return navigation; no public HTTP API is introduced.

**Scale/Scope**: One room and one local date per section, with a set of configured tags per entry flow; affects Daily Practice UI, service/contracts, assignment persistence, and focused tests.

## Constitution Check

The constitution file currently contains unfilled template placeholders and does not define ratified project principles or gates. No explicit constitutional rule can be evaluated as pass/fail. Applicable established project constraints are the existing App → Application → Domain/Infrastructure layering, learner-scoped data access, and automated coverage in the existing test projects. The plan follows these constraints and adds no new project.

**Pre-research gate**: Pass with no defined constitutional violations. **Post-design gate**: Pass; same layer boundaries are retained, persistence changes are migrated on both supported providers, and focused tests are planned.

## Project Structure

### Documentation (this feature)

```text
specs/011-daily-practice-tag-filter/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   └── daily-practice-tag-selection.md
└── tasks.md
```

### Source Code (repository root)

```text
src/
├── TypingNeko.App/Components/Pages/
│   ├── DailyPractice.razor
│   └── TypingTest.razor
├── TypingNeko.Application/
│   ├── Contracts/DailyPracticeContracts.cs
│   └── Services/DailyPracticeService.cs
├── TypingNeko.Domain/Entities/
│   └── DailyPracticeEntities.cs
├── TypingNeko.Infrastructure/Persistence/
│   ├── TypingNekoDbContext.cs
│   └── Migrations/
└── TypingNeko.Infrastructure.PostgresMigrations/Migrations/

tests/
├── TypingNeko.App.Tests/
│   └── DailyPracticeRoomSelectionTests.cs
├── TypingNeko.Application.Tests/
│   └── DailyPracticeTests.cs
└── TypingNeko.Domain.Tests/
```

**Structure Decision**: Continue in the existing layered .NET solution. The Blazor page owns chooser and navigation state; application contracts and `DailyPracticeService` validate and apply selected tags; assignment identity and migrations persist distinct sections. App and Application test projects cover UI flow and service/persistence behavior.

## Phase 0: Research

Completed in [research.md](research.md). Existing code confirms direct service injection from Blazor, learner-owned tag settings, OR tag matching, assignment-linked progress, and separate SQLite/PostgreSQL migration tracks. The main design decisions are selection continuity and stable assignment identity; see research for alternatives and legacy data strategy.

## Phase 1: Design

- [Data model](data-model.md): defines selected-tag canonical identity, assignment snapshot/key, migration compatibility, and invariants.
- [UI/application contract](contracts/daily-practice-tag-selection.md): defines chooser states, validation, filtering guarantees, and navigation continuity. No external HTTP API is added.
- [Quickstart](quickstart.md): defines focused automated and end-to-end validation, including migration compatibility and same/different-set progress checks.

### Post-design Constitution Check

Pass. The design remains within existing application boundaries, uses the current authenticated workspace identity, preserves learner data and history, and scopes persistence changes to the existing providers and test suites. No new project or external dependency is required.

## Agent Context

The repository contains no agent-context update script (no `update-agent-context.ps1` or equivalent under `.specify/scripts`) and no root `AGENTS.md`; therefore there was no supported project context update command to run. Feature-specific implementation context is documented in this plan and its referenced artifacts.

## Complexity Tracking

No constitution violations or additional projects are proposed. Adding a selection-aware assignment key and provider migrations is required by the accepted requirement that different tag sets have separate persistent sections and progress; filtering only in the UI/session would not satisfy it.
