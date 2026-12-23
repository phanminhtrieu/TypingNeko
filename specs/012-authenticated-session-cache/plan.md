# Implementation Plan: Authenticated Session Metadata Cache

**Branch**: `dev` | **Date**: 2026-12-21 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `specs/012-authenticated-session-cache/spec.md`

## Summary

Cache only a compact, versioned map of active vocabulary counts keyed by room in the existing protected authentication cookie. Initialize the map before issuing the Google or Development sign-in ticket; refresh it only after successful Sync (`success` or `empty`) and successful activation/deactivation, through same-origin browser HTTP responses that can issue an updated cookie. Return updated counts to the active circuit for immediate UI updates. Counts remain derived from learner- and room-scoped authoritative storage. Missing, invalid, or oversized maps fall back to authoritative reads and never affect authorization.

The feature reduces repeated aggregate count reads but does not eliminate room-list requests or the Hypothesis membership refresh currently coupled with `GetRoomsAsync`. Avoid claiming those external requests disappear.

## Technical Context

**Language/Version**: C# / .NET 10

**Primary Dependencies**: ASP.NET Core cookie authentication and Data Protection, Razor Components Interactive Server, EF Core, PostgreSQL, Google OpenID Connect

**Storage**: Existing PostgreSQL `VocabularyEntries` and `HypothesisRooms` remain authoritative; no database migration. A compact optional count map is carried in the existing protected cookie ticket.

**Testing**: xUnit; ASP.NET Core integration tests using `Microsoft.AspNetCore.Mvc.Testing`; application-layer tests for scoped vocabulary/Sync behavior.

**Target Platform**: ASP.NET Core web application hosted behind an HTTPS-capable web server/proxy.

**Project Type**: Multi-project web application (`App`, `Application`, `Domain`, `Infrastructure`, `Infrastructure.PostgresMigrations`).

**Performance Goals**: For repeated room-summary reads with a valid cached count, avoid repeating the aggregate active-count query; measure count-query/metadata lookup reduction against baseline, targeting the spec's 80% reduction. Keep added protected-cookie size under a conservative measured deployment budget.

**Constraints**: Preserve fixed 30-day non-sliding sign-in, HttpOnly/SameSite/Secure cookie settings, Google identity/workspace isolation, and authorization behavior. Cookie data is sent with requests and limited by browser and proxy header sizes. Cache only integer counts keyed by room; never cache words, credentials, tags, or room lists. Do not truncate an oversized map or fail sign-in.

**Scale/Scope**: One count per learner-owned room; room count is not assumed to be globally bounded. Cache is optional when it exceeds the protected-cookie size budget. Affects sign-in ticket construction, authenticated room-count reads, Sync and vocabulary activation/deactivation responses, and pages that initiate those mutations.

## Constitution Check

The checked-in constitution contains only unfilled template placeholders; it establishes no enforceable principles or gates. No constitution violations are identified. Feature-specific quality gates:

- **Security and ownership**: Required. Counts are protected ticket data and remain keyed/scoped by authenticated workspace and room; counts never grant authorization.
- **Data minimization and cookie size**: Required. Only bounded integer counts are cached; overflow falls back without truncation or sign-in failure.
- **Test coverage**: Required. Cover cookie issuance, successful and failed mutation paths, fallback reads, expiry/sign-out, account isolation, and cookie-size handling.
- **Persistence**: No schema change or data migration.

**Gate result before research**: PASS (project constraints verified; no ratified constitution rules to conflict with).

## Project Structure

### Documentation (this feature)

```text
specs/012-authenticated-session-cache/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   └── session-cookie.md
└── tasks.md                 # Produced by /speckit.tasks
```

### Source Code (repository root)

```text
src/
├── TypingNeko.App/
│   ├── Authentication/      # Ticket enrichment and count-map parsing/refresh
│   ├── Components/Pages/    # Consume cached counts; invoke HTTP mutation paths
│   └── Program.cs           # OIDC/development issuance and authenticated endpoints
├── TypingNeko.Application/
│   └── Services/            # Authoritative room count query and mutation results
├── TypingNeko.Domain/       # Existing room/vocabulary entities; no schema change
└── TypingNeko.Infrastructure/ # Existing persistence and EF Core access

tests/
├── TypingNeko.App.Tests/          # Cookie/endpoint/integration tests
├── TypingNeko.Application.Tests/  # Room scoping and active-count tests
└── TypingNeko.Domain.Tests/       # Existing domain suite, if count semantics apply
```

**Structure Decision**: Follow the existing layered .NET solution and keep the cache format/authentication behavior in the App layer, with authoritative count aggregation close to existing Application services. Do not add a new project, database entity, migration, or distributed cache. Interactive-server Sync and activation/deactivation actions use same-origin browser HTTP mutation requests so updated cookie tickets reach the browser; response counts update the active circuit's in-memory display snapshot. Do not try to set cookies from circuit events or server-side HTTP requests without the user's browser cookie.

## Phase 0: Research Findings

See [research.md](research.md). Research verified the current cookie lifecycle, count semantics, mutation paths, and the fact that room-list refreshes may still call Hypothesis. Decisions include explicit pre-ticket enrichment, a single compact versioned claim, HTTP-based cookie refresh after successful mutations, bounded cookie-size behavior, and authoritative fallback.

## Phase 1: Design

- [Data model](data-model.md): optional per-room active-count map in the authenticated ticket; no database schema changes.
- [Cookie and refresh contract](contracts/session-cookie.md): claim scope, fallback, size behavior, and affected existing HTTP flows.
- [Validation guide](quickstart.md): automated and manual scenarios for account isolation, Sync/activation, failures, expiry, and size.

**Constitution re-check after design**: PASS. The design keeps authorization independent from cached values, minimizes cookie contents, and includes fallback and tests for size/security conditions.

## Agent Context

No agent-context update script (`update-agent-context.ps1` or equivalent), root `AGENTS.md`, or Copilot instructions file exists in this checkout, so no supported context-refresh command or generated project context file was available. Feature-specific implementation context is documented in this plan and the linked research/design artifacts.

## Complexity Tracking

No constitution violations or additional architectural projects are proposed. Routing existing Interactive Server mutations through same-origin browser HTTP endpoints is necessary because cookie `Set-Cookie` headers can only be issued on an HTTP response; updating a cookie from a circuit event would not reliably update the browser.
