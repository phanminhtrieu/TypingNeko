# Implementation Plan: Daily Practice Mode

**Branch**: `dev` | **Feature**: `006-daily-practice` | **Date**: 2026-12-20 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/006-daily-practice/spec.md`

## Summary

Add a distinct Daily practice route alongside room practice. A learner selects a room and a date from a Monday–Sunday week strip; the section contains every eligible Hypothesis annotation created on that exact local date, with no count cap. Persist a stable per-learner/per-room/per-date snapshot so retries and completion remain consistent. Preserve annotation creation instants from Hypothesis, derive date bounds from consecutive local midnights (including DST), and enforce future-day access in the application service. Fix arrow navigation by updating route query state through Blazor `NavigationManager`, not a standalone `history.replaceState`, and make schedule loads latest-request-wins. Preserve room practice and both SQLite and PostgreSQL support.

## Technical Context

**Language/Version**: C# / .NET 10

**Primary Dependencies**: ASP.NET Core Blazor Interactive Server, Entity Framework Core 10, SQLite, Npgsql/PostgreSQL

**Storage**: Existing relational model with SQLite default and PostgreSQL deployment option; provider-specific EF migrations are maintained separately.

**Testing**: xUnit; application service tests use in-memory SQLite, component tests use bUnit, and migration tests cover provider schemas.

**Target Platform**: Authenticated web application, desktop and mobile browsers.

**Project Type**: Layered web application (App, Application, Domain, Infrastructure).

**Performance Goals**: Week schedule and selection remain responsive for one learner and one room; no bulk schedule query beyond the displayed week is required.

**Constraints**: Preserve room/learner isolation and existing practice history; enforce future-date rejection in application services; support both migration assemblies; retain the existing practice route behavior. Existing annotation rows have no reliable creation instant and must not infer one from edit/import timestamps.

**Scale/Scope**: One daily schedule view and query path, one immutable assignment snapshot per learner/room/date, annotation timestamp persistence/filtering, a stable annotation-level practice-target identity, and an optional assignment reference on sessions. A day may include any number of eligible annotations.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

The checked-in constitution contains only unfilled template placeholders, so it defines no ratified principles or blocking gates. Design follows existing layered boundaries, room/learner isolation, and test conventions. No new external service or public HTTP API is introduced.

**Gate result**: PASS (no active constitution rules to violate; existing data boundaries and tests are preserved). Code inspection found no date-based assignment model and no locally stored Hypothesis creation timestamp; this plan adds both without backfilling dates from unrelated timestamps.

**Post-design gate**: PASS. Annotation creation instants are nullable and never inferred from edit/import timestamps; all qualifying source annotations are snapshotted without a cap using annotation IDs as daily targets; session linkage remains nullable for legacy compatibility; DST-safe date intervals and repeatable Blazor query navigation are specified; both provider migration histories and service/UI/migration validation are included.

## Project Structure

### Documentation (this feature)

```text
specs/006-daily-practice/
├── plan.md              # This file (/speckit.plan command output)
├── research.md          # Phase 0 output (/speckit.plan command)
├── data-model.md        # Phase 1 output (/speckit.plan command)
├── quickstart.md        # Phase 1 output (/speckit.plan command)
├── contracts/           # Phase 1 output (/speckit.plan command)
└── tasks.md             # Phase 2 output (/speckit.tasks command - NOT created by /speckit.plan)
```

### Source Code (repository root)
```text
src/TypingNeko.App/Components/Pages/       # Daily schedule page and dashboard entry point
src/TypingNeko.App/Components/Layout/      # Navigation entry if appropriate
src/TypingNeko.Domain/Entities/            # Annotation creation timestamp and daily assignment entities
src/TypingNeko.Infrastructure/Hypothesis/  # Deserialize Hypothesis annotation created timestamp
src/TypingNeko.Application/Contracts/      # Schedule/day view contracts
src/TypingNeko.Application/Services/       # Preserve source creation timestamp, daily assignments, and date filtering
src/TypingNeko.Infrastructure/Persistence/ # EF model configuration and follow-up SQLite migration
src/TypingNeko.Infrastructure.PostgresMigrations/Migrations/ # PostgreSQL follow-up migration/snapshot
tests/TypingNeko.Application.Tests/         # Assignment, date, isolation, and persistence tests
tests/TypingNeko.App.Tests/                 # Daily page and accessibility-state tests
```

**Structure Decision**: Extend existing projects and conventions; do not introduce a new project or external API. Use a dedicated `/daily` page with optional `groupId`, persist Hypothesis `created` instants on annotations, and add date/source-scoped day snapshots with source annotation identity. Query-state changes must use Blazor navigation so component parameters and address bar remain synchronized.

**Migration decision**: Add a new migration to each provider history for annotation creation timestamps, timezone-pinned assignments, source annotation IDs, and daily attempt target identity. Retire provisional random/capped assignment snapshots from the first implementation by detaching their sessions and deleting those invalid snapshots; preserve all session and attempt history.

## Complexity Tracking

No constitution violations or additional projects are proposed; complexity exceptions are not applicable.
