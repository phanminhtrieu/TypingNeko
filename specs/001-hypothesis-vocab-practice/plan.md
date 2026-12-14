# Implementation Plan: Hypothesis Vocabulary Typing Practice

**Branch**: `001-hypothesis-vocab-practice`  
**Date**: 2026-12-14  
**Spec**: [spec.md](./spec.md)

## Summary

Build a .NET 10 Blazor application that imports highlighted vocabulary annotations tagged `vocab` from Hypothesis, manages the imported list, runs character-checked typing sessions, and stores learner progress. Hypothesis credentials remain server-side, with EF Core persistence and an explicit synchronization flow.

## Technical Context

- **Language/Runtime**: C# on .NET 10
- **UI**: Blazor Server with interactive components
- **Application style**: Modular server application with Razor components
- **Data**: EF Core with SQLite for local/MVP persistence
- **External integration**: Hypothesis API v1 search and profile endpoints
- **Authentication**: Learner application account or single-user local profile for MVP; Hypothesis API token stored outside source control
- **Testing**: xUnit, bUnit for components, EF Core in-memory/SQLite for integration tests
- **Primary performance target**: Sync 95% of valid annotations within 30 seconds
- **Scale target**: Small personal learning product; one account is sufficient for MVP
- **Security constraints**: No Hypothesis credentials or personal annotation text in browser JavaScript or logs

## Constitution Check

No `.specify/memory/constitution.md` exists in this workspace. The plan therefore applies standard quality gates: testable behavior, bounded MVP scope, secure credential handling, measurable success criteria, and no unresolved planning clarifications.

## Project Structure

```text
TypingNeko/
├── src/
│   ├── TypingNeko.App/                 # Blazor Server host and Razor components
│   ├── TypingNeko.Application/         # Services, DTOs, and use cases
│   ├── TypingNeko.Domain/              # Entities and domain rules
│   └── TypingNeko.Infrastructure/      # EF Core and Hypothesis API adapters
├── tests/
│   ├── TypingNeko.Domain.Tests/
│   ├── TypingNeko.Application.Tests/
│   └── TypingNeko.App.Tests/
└── specs/001-hypothesis-vocab-practice/
```

## Implementation Design

### 1. Import Hypothesis annotations

- Call `GET /api/search` from a server-side HTTP client.
- Filter returned annotations by the `vocab` tag.
- Use annotation `target[].selector[].exact` text as the highlighted candidate, with `text` as fallback only when no exact selector exists.
- Normalization produces a case-insensitive deduplication key while preserving a readable display value.
- Sync replaces active import membership while retaining historical practice attempts.
- Retry once on transient failures and expose success, failure, partial, and empty states to the UI.

### 2. Vocabulary management

- Store learners, unique vocabulary entries, annotation source links, active state, and normalized text.
- Learners may search, exclude/include, remove, or confirm phrase entries.
- Removed entries remain referenced by historical attempts.

### 3. Typing sessions

- Build a session from selected active vocabulary entries.
- Compare typed text character by character.
- Preserve a retry flow after incorrect submission.
- Record attempt accuracy, elapsed time, error count, and completion state.

### 4. Progress

- Aggregate session words attempted, words completed, accuracy, elapsed time, and per-word improvement.
- Use server-side persistence and server-validated session results.

## Post-Design Constitution Re-check

- Scope remains bounded to Hypothesis vocabulary import and typing practice.
- Data boundaries preserve credentials and private annotation text on the server.
- Data and interface designs remain testable and provider-independent where practical.
- No unresolved technical clarification remains.
- No agent-context update script exists in this workspace, so no agent file was generated or modified.

## Constitution Gates

- **Scope gate**: Pass. The plan implements only the specified vocabulary practice workflow.
- **Data gate**: Pass. Credentials and private text stay in server-side configuration/storage.
- **Testing gate**: Pass. Domain, application, component, and integration validation are planned.
- **Measurable acceptance gate**: Pass. The plan maps directly to the specification success criteria.
- **Unresolved clarification gate**: Pass. No critical [NEEDS CLARIFICATION] items remain.

## Complexity Tracking

No constitution violations require an exception.

## Milestones

1. Create solution and persistence model.
2. Implement Hypothesis API synchronization and deduplication.
3. Implement vocabulary search and selection UI.
4. Implement typing session and character-level feedback.
5. Implement session history and progress views.
6. Validate end-to-end with automated and manual scenarios.
