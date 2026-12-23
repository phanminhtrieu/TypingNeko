# Implementation Plan: Typing Annotation Comments

**Branch**: `014-typing-annotation-comments` (current checkout branch unavailable) | **Date**: 2026-12-22 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from [spec.md](spec.md)

## Summary

Show the learner’s own Hypothesis annotation comment in a floating overlay as soon as the typed word or phrase exactly matches, before the existing Space/Enter submission action. Persist the annotation body and author identity separately from its highlight; preload comments for only the selected practice words, filter by learner, room, source relationship, and connected Hypothesis identity, and render as plain text in an overlay that does not alter layout or practice progression.

## Technical Context

**Language/Version**: C# / .NET 10; browser ES modules (JavaScript)

**Primary Dependencies**: ASP.NET Core Razor Components with interactive server rendering, Entity Framework Core 10, existing Hypothesis API client and practice JS module

**Storage**: EF Core database; SQLite by default, PostgreSQL when configured. Both migration sets require the nullable annotation body and author identity fields.

**Testing**: xUnit application/domain tests; bUnit app tests; SQLite in-memory and migration tests; JavaScript/DOM interaction coverage where existing harnesses allow

**Target Platform**: ASP.NET Core web app in desktop, tablet, and mobile browsers

**Project Type**: Multi-project web application (App, Application, Domain, Infrastructure, PostgreSQL migrations)

**Performance Goals**: No network request at exact completion; retrieve comments from local storage during session initialization for no more than the existing 100 selected words; show the overlay in the same client event as exact text completion.

**Constraints**: Keep current vocabulary eligibility and Space/Enter submission/progression behavior. Enforce learner/room and annotation-author isolation. Render untrusted comment content as literal text. Overlay must not participate in layout flow or obscure practice controls.

**Scale/Scope**: Annotation metadata and comment strings for the current practice session only; no new public HTTP endpoint, comment thread/replies, or persisted practice-comment history.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

The checked-in `.specify/memory/constitution.md` contains only unfilled template placeholders; it defines no ratified principles, constraints, or quality gates. **Gate: PASS (no ratified gates defined).** Apply existing repository boundaries, preserve learner/room isolation, validate provider migrations, and keep the client rendering safe.

## Project Structure

### Documentation (this feature)

```text
specs/014-typing-annotation-comments/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/typing-annotation-comments-ui.md
└── tasks.md              # Phase 2 output; not produced by plan
```

### Source Code (repository root)

```text
src/
├── TypingNeko.App/
│   ├── Components/Pages/TypingTest.razor          # Preload and pass per-word comments
│   ├── Components/Pages/TypingTest.razor.js       # Exact-match state and safe overlay rendering
│   └── wwwroot/app.css                            # Responsive, non-layout overlay
├── TypingNeko.Application/
│   ├── Services/HypothesisSyncService.cs           # Map/update annotation body and author
│   └── Services/                                  # Resolve comments by practice-item relationship
├── TypingNeko.Domain/
│   └── Entities/HypothesisAnnotation.cs            # Persist body and author identifier
├── TypingNeko.Infrastructure/
│   ├── Hypothesis/HypothesisModels.cs               # Map Hypothesis body and author fields
│   └── Persistence/Migrations/                      # SQLite migration and model snapshot
└── TypingNeko.Infrastructure.PostgresMigrations/
    └── Migrations/                                  # PostgreSQL migration and model snapshot

tests/
├── TypingNeko.Application.Tests/                    # Sync, association, ownership, migration tests
└── TypingNeko.App.Tests/                            # Practice payload and UI behavior tests
```

**Structure Decision**: Extend existing projects and service boundaries. Add a focused application query for comments if needed to keep practice-item association and ownership filtering separate from source-context extraction. The internal browser payload is documented as a UI contract; no public endpoint or new frontend project is introduced.

## Phase 0: Research

Decisions and alternatives are documented in [research.md](research.md). Key findings: Hypothesis `text` currently serves as a last-resort highlight and is not separately persisted; annotation author identity is not yet mapped; ordinary vocabulary entries can have multiple matching annotations while daily words retain an exact source annotation ID; and practice input is initialized with a bounded browser-side word payload.

## Phase 1: Design

- [data-model.md](data-model.md) defines persisted nullable annotation body/author data, practice-session comments, ownership and de-duplication, and exact-match display lifecycle.
- [contracts/typing-annotation-comments-ui.md](contracts/typing-annotation-comments-ui.md) describes the internal session payload, keyboard transitions, safe rendering, and responsive overlay guarantees.
- [quickstart.md](quickstart.md) defines automated and manual validation for sync, database providers, item associations, exact-match timing, retries, and viewport behavior.
- Database migrations are required for SQLite and PostgreSQL; old rows with null fields display no comment until successfully synchronized.
- Agent-context refresh was not run: no `update-agent-context` script or equivalent exists in `.specify/scripts` in this checkout.

## Constitution Check (Post-Design)

The constitution remains an unfilled template with no ratified gates. The design reuses the current app, application service, EF persistence and practice JS boundaries; it adds no public API or project, retains learner/room scoping, and includes both-provider migration tests plus safe text rendering. **Gate: PASS (no ratified gates defined).**

## Complexity Tracking

No constitution violations. Two annotation metadata fields and the corresponding provider migrations are required to keep the direct comment body separate from highlighted text and to restrict display to the connected learner’s own annotation comments. No new architectural project or public service is introduced.
