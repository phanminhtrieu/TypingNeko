# Implementation Plan: Typing Word Trace

**Branch**: `dev` | **Date**: 2026-12-19 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from [spec.md](spec.md)

## Summary

Add an ordered, accessible word-trace menu for every active typing session with at least one word. It identifies upcoming, current, submitted, and completed words, including during the existing context pause and on the completion result. Render trace rows from the session's ordered words in Blazor and synchronize transient progress from the existing JavaScript-owned keyboard session; provide smooth auto-scroll with a visually hidden but operable scrollbar. Keep the typing target viewport-centered. Allow click/tap/Enter/Space on native retry buttons for every submitted/completed row during active normal practice. Retry uses a separate temporary target while preserving the normal cursor/count/order, discards partial input for the suspended current word, then resumes it with empty input and preserves all other completed progress. Record retries through the existing attempt persistence path. Tab from the typing surface focuses the trace for keyboard review, Tab continues normal focus order from the trace, and Escape restarts. Do not add new persistence schema or APIs.

## Technical Context

**Language/Version**: C# / .NET 10; JavaScript ES modules; HTML/CSS

**Primary Dependencies**: ASP.NET Core Blazor Interactive Server, existing JavaScript interop, xUnit, bUnit

**Storage**: No changes; existing app uses SQLite locally and configurable PostgreSQL in deployments. Trace state is transient.

**Testing**: `dotnet test TypingNeko.slnx`; focused bUnit component tests plus browser validation for JavaScript progression

**Target Platform**: Responsive web application in modern desktop and mobile browsers; ASP.NET Core server

**Project Type**: Full-stack web application (Blazor Interactive Server + browser JavaScript)

**Performance Goals**: Trace state changes appear in the same client-side transition as the typing progress; no per-keystroke server roundtrip.

**Constraints**: Preserve existing typing/context flow; include trace for sessions with one or more words and keep up to 100 words reviewable; maintain visible focus indication and keyboard scrolling despite hiding the scrollbar; honor reduced-motion preferences; keep prompt viewport-centered; allow every submitted/completed row to start a retry with deterministic resume behavior, discard suspended partial input immediately, and reuse attempt persistence; no new API, storage schema, or test framework. Change existing Tab-to-restart behavior to Tab-to-trace and retain Escape-to-restart.

**Scale/Scope**: One practice screen; session size maximum 100 words; one active client-side trace per practice session.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

The repository constitution is still the untouched placeholder template, so it defines no project-specific enforceable principles. Apply standard project-fit gates based on inspected code and the feature spec:

- Keep the feature within the existing Blazor page and JS module; avoid new projects/services/persistence for transient UI state.
- Preserve existing typing semantics and route/session behavior.
- Cover rendered states with focused component tests and run the existing .NET suite.
- Keep UI states accessible and responsive, including a focusable trace container, native retry buttons for submitted/completed rows, normal Tab exit, Escape restart, hidden-but-operable scrollbar, smooth progress-driven scrolling, reduced-motion behavior, viewport-centered prompt, and retry/resume semantics; include manual browser validation because no JS/browser test harness exists.

**Gate result**: PASS. No architecture, persistence, dependency, or API expansion is proposed.

## Project Structure

### Documentation (this feature)

```text
specs/005-typing-word-trace/
├── plan.md              # This file (/speckit.plan command output)
├── research.md          # Phase 0 output (/speckit.plan command)
├── data-model.md        # Phase 1 output (/speckit.plan command)
├── quickstart.md        # Phase 1 output (/speckit.plan command)
├── contracts/           # Phase 1 output (/speckit.plan command)
└── tasks.md             # Phase 2 output (/speckit.tasks command - NOT created by /speckit.plan)
```

### Source Code (repository root)
```text
src/TypingNeko.App/Components/Pages/
├── TypingTest.razor       # Trace markup and session word projection
└── TypingTest.razor.js    # Live trace state updates at typing transitions
src/TypingNeko.App/wwwroot/
└── app.css                # Desktop/mobile trace layout and states
tests/TypingNeko.App.Tests/
└── ComponentsTests.cs     # bUnit rendering and trace semantics
```

**Structure Decision**: Extend existing typing page, its colocated JS session module, global app stylesheet, and application component tests. The browser remains the live progress source, while the component-provided word sequence remains authoritative for trace content and ordering.

## Phase 0: Research

See [research.md](research.md) for verified architecture findings and decisions. All implementation choices are resolved; there are no outstanding `NEEDS CLARIFICATION` items.

## Phase 1: Design

- Derived transient state and transitions: [data-model.md](data-model.md)
- UI behavior/accessibility contract: [contracts/typing-word-trace-ui.md](contracts/typing-word-trace-ui.md)
- Validation steps: [quickstart.md](quickstart.md)

**Constitution re-check**: PASS. The design adds no schema or endpoint, reuses existing attempt persistence and JavaScript progression, uses the current test stack, and documents accessible responsive behavior, shortcut migration, hidden-scrollbar keyboard operation, reduced-motion handling, centered prompt, retry/resume and metric semantics, and browser validation.

## Complexity Tracking

No constitution violations or added architectural complexity.
