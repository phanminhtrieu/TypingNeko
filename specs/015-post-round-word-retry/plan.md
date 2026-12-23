# Implementation Plan: Post-Round Word Retry

**Branch**: `015-post-round-word-retry` | **Date**: 2026-12-23 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `specs/015-post-round-word-retry/spec.md`

## Summary

Add a context-stage Retry/Not retry decision to each correctly completed word in the initial pass. Keep the decision, ordered retry selection, and one optional follow-up pass in the existing browser practice session; persist retry typing through the existing attempt flow and complete the existing server session only after all required rounds finish. Build the choice UI using TypingNeko's current dark neutral and amber/green visual language. See [research.md](research.md) for the architecture decisions.

## Technical Context

**Language/Version**: C# 14 / .NET 10; ECMAScript modules supported by the app's browser and Node test runtime.

**Primary Dependencies**: ASP.NET Core Blazor Interactive Server, existing JavaScript typing module, EF Core persistence; no new runtime dependency planned.

**Storage**: Existing SQLite/PostgreSQL through EF Core. Retry selection and round cursor are transient client state; successful retry attempts use existing persisted `PracticeAttempt` records; no schema change planned.

**Testing**: xUnit and bUnit in `tests/TypingNeko.App.Tests` and `tests/TypingNeko.Application.Tests`; Node built-in `node:test` for isolated round/decision state; `dotnet test TypingNeko.slnx` for full regression.

**Target Platform**: Authenticated TypingNeko web application in supported desktop, tablet, and mobile browsers.

**Project Type**: Blazor web application with application/domain/infrastructure layers.

**Performance Goals**: Choice selection and confirmation update immediately in the active browser session; no additional network round-trip until the existing attempt persistence/completion calls.

**Constraints**: Preserve context loading/fallback, case-insensitive typing, word trace and its existing immediate trace-row retry behavior, existing summary calculations, daily assignment rules, keyboard operation, reduced-motion support, and centered typing prompt. Keep post-round state separate from trace-row retry state. No persistent retry state or further retry-of-retry round.

**Scale/Scope**: One transient decision per initial-round word; at most one optional retry pass containing a subset of the session's original words. No new service, database entity, migration, or public endpoint.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

The repository's `.specify/memory/constitution.md` contains only the unfilled template placeholders; it defines no ratified project principles, constraints, or quality gates. No binding constitution gates can be evaluated from that file. Based on the available requirements, the plan passes these baseline checks:

- **Scope / simplicity**: Pass — reuse the existing session and attempt lifecycle; no new persistence or runtime package.
- **Testability**: Pass — isolate state transitions for unit tests and retain application/UI regression coverage.
- **Compatibility**: Pass — defer session completion through retry rounds and preserve existing daily assignment and summary paths.
- **Accessibility / visual continuity**: Pass — keyboard plus pointer/touch controls, explicit state, responsive layout, and existing theme alignment are required.

No gate failure or unjustified complexity identified.

## Project Structure

### Documentation (this feature)

```text
specs/015-post-round-word-retry/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/typing-round-interaction.md
└── tasks.md             # Produced by the separate tasks workflow
```

### Source Code (repository root)

```text
src/TypingNeko.App/Components/Pages/
├── TypingTest.razor             # Choice markup/accessibility and client callbacks
├── RetryDecision.razor          # Focused, independently renderable choice controls
├── TypingTest.razor.js          # Typing lifecycle integration and round transitions
src/TypingNeko.App/wwwroot/js/TypingRoundState.mjs # Pure browser-importable round state
src/TypingNeko.App/wwwroot/app.css # Responsive controls aligned with current theme
tests/TypingNeko.App.Tests/
├── ComponentsTests.cs           # Rendered control and accessibility contract
└── TypingRoundStateTests.mjs    # Node tests for keyboard decision and round transitions
tests/TypingNeko.Application.Tests/
└── DailyPracticeTests.cs        # Repeated attempt and deferred daily completion regression
```

**Structure Decision**: Keep behavior with the existing typing page and its browser module. Extract only deterministic decision/round transitions into a small dependency-free ECMAScript module so keyboard semantics and one-follow-up-pass behavior can be tested using Node's built-in runner. Keep this round state independent from the existing trace-row retry detour; preserve the trace's original word order and identify the follow-up round's active target/progress. No application-service, domain-entity, contract DTO, infrastructure, migration, or public API changes are expected. The UI contract is documented in [contracts/typing-round-interaction.md](contracts/typing-round-interaction.md).

## Phase 0: Research

Completed in [research.md](research.md). Repository exploration confirmed the browser module owns the current word cursor, context pause, typing counters, and completion handoff; the server persists attempts and marks one regular/Daily Practice session complete. Research resolved transient-state ownership, deferred completion, retry ordering, metrics behavior, UI input semantics, and validation strategy. No unresolved technical unknowns remain.

## Phase 1: Design

- [Data model](data-model.md): defines transient client round/selection state and unchanged existing persisted records.
- [UI interaction contract](contracts/typing-round-interaction.md): specifies keyboard, pointer/touch, accessibility, context pause, and round handoff behavior. No external HTTP/API contract is applicable.
- [Quickstart](quickstart.md): runnable validation scenarios for keyboard, pointer/touch, no-retry, retry-round, and Daily Practice paths.
- Agent context update: no update-agent-context script exists under `.specify/scripts` in this repository, so no generated agent context could be refreshed.

## Constitution Check (post-design)

Pass — design remains transient and session-scoped, uses existing persistence and completion services, adds no runtime package or database migration, and has testable UI/state contracts. The constitution file remains an unfilled template with no additional gates.

## Complexity Tracking

No constitution violations or justified complexity exceptions.
