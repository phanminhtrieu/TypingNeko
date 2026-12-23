# Implementation Plan: Hypothesis Context Cache

**Branch**: planned `013-hypothesis-context-cache` (current checkout: `dev`) | **Date**: 2026-12-22 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from [spec.md](spec.md)

## Summary

Persist Hypothesis source context in the existing annotation database record and make successfully extracted contexts and usable selector excerpts durable cache hits. The application already stores context sentence, match range, status, and timestamp on `HypothesisAnnotation`; the plan reuses that schema and keeps available entries reusable without age expiry. A successful room sync that changes an annotation's source URI, highlighted text, or quote selectors invalidates only that annotation, and its context is refreshed lazily on the next request. At practice-session start, preload reusable database contexts before enabling typing input; a later reveal of a preloaded context renders synchronously and makes no Hypothesis or source-page request.

## Technical Context

**Language/Version**: C# / .NET 10

**Primary Dependencies**: ASP.NET Core / Blazor Server, Entity Framework Core 10, existing `ISourcePageProvider`

**Storage**: Existing EF Core database schema, with SQLite and PostgreSQL providers; no schema change planned

**Testing**: xUnit; focused application-service/cache tests, migration/model tests, and app ownership tests

**Target Platform**: ASP.NET Core web application, deployed with SQLite for local use and PostgreSQL for hosted use

**Project Type**: Multi-project web application (App, Application, Domain, Infrastructure, PostgreSQL migrations)

**Performance Goals**: Complete database preload of reusable contexts before accepting input; cache-hit reveal is synchronous and makes no Hypothesis or source-page request; maintain existing bounded cold-fetch timeout and source safety limits

**Constraints**: Context is optional to practice; retain learner/room/session authorization, URI validation, sentence and match-range validation, and provider parity

**Scale/Scope**: Annotation-level saved context across existing learner workspaces and rooms; no new API endpoint, entity, table, or migration

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

The checked-in `.specify/memory/constitution.md` contains only unfilled template placeholders; it defines no ratified principles, constraints, or quality gates. Therefore there are no project-constitution violations to evaluate. The plan applies the repository's existing patterns: reuse the annotation-level cache, preserve workspace and room ownership, keep external source fetches bounded, and validate both database providers. **Gate: PASS (no ratified gates defined).**

## Project Structure

### Documentation (this feature)

```text
specs/013-hypothesis-context-cache/
├── plan.md              # This file (/speckit.plan command output)
├── research.md          # Phase 0 output (/speckit.plan command)
├── data-model.md        # Phase 1 output (/speckit.plan command)
├── quickstart.md        # Phase 1 output (/speckit.plan command)
└── tasks.md             # Phase 2 output (/speckit.tasks command - NOT created by /speckit.plan)
```

### Source Code (repository root)
```text
src/
├── TypingNeko.App/
│   └── Components/Pages/TypingTest.razor      # Existing context UI/JS interop entry point
├── TypingNeko.Application/
│   └── Services/
│       ├── VocabularyContextService.cs         # Context read, persistence, aggregation
│       ├── AnnotationContextCachePolicy.cs     # Cache freshness/invalidation rules
│       └── HypothesisSyncService.cs            # Per-room source metadata updates
├── TypingNeko.Domain/
│   └── Entities/HypothesisAnnotation.cs        # Existing context fields
├── TypingNeko.Infrastructure/
│   └── Persistence/                            # EF model and SQLite migrations
└── TypingNeko.Infrastructure.PostgresMigrations/
    └── Migrations/                             # PostgreSQL migrations and model snapshot

tests/
├── TypingNeko.Application.Tests/               # Cache, context service, sync, DB migration tests
└── TypingNeko.App.Tests/                       # Authenticated workspace and route isolation tests
```

**Structure Decision**: Extend existing application and infrastructure services in place. The feature is internal to the Blazor typing flow; no new frontend project or public contract is needed. No new migration is planned because all context fields already exist in both provider schemas.

## Phase 0: Research

Research findings and evaluated alternatives are recorded in [research.md](research.md). Context currently lives on `HypothesisAnnotation`; warm reads avoid external requests, but asynchronous client preload can race with typing. The revised design gates typing readiness on a database-only preload of reusable contexts. Available context is reusable until a successful room sync changes its source identity/selectors. Source-page extraction stays lazy for misses and invalidated entries and is not part of session preload.

## Phase 1: Design

- [data-model.md](data-model.md) documents the existing annotation-level context fields, validation, and state transitions. No new entity or migration is introduced.
- No `contracts/` artifacts are required: this change does not add or modify an external interface; the existing Blazor-to-service JS interop remains internal.
- [quickstart.md](quickstart.md) defines focused automated and end-to-end validation scenarios, including delayed-preload readiness and synchronous context reveal.
- Agent-context update was not run: this repository has no `.specify/scripts/powershell/update-agent-context.ps1` or equivalent agent-context script, and no existing Copilot/AGENTS context file was found to update.

## Constitution Check (Post-Design)

The constitution remains an unfilled template with no ratified gates. The design reuses existing schema and service boundaries, adds no new project or external API, retains authorization and source-fetch safety, and defines focused persistence/behavior tests. **Gate: PASS (no ratified gates defined).**

## Complexity Tracking

> **Fill ONLY if Constitution Check has violations that must be justified**

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| None | N/A | No constitution violations or new architectural layers are required. |
