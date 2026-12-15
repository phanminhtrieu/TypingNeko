# Implementation Plan: Hypothesis Room Vocabulary Sync

**Branch**: `main`  
**Date**: 2026-12-15  
**Spec**: [spec.md](./spec.md)

## Summary

Show the learner's joined Hypothesis groups on the dashboard and let them synchronize one chosen group at a time. Store vocabulary, removal state, and sync outcomes per group, and carry the selected group through vocabulary review and practice so separate rooms never affect each other. Preserve existing imported data and practice history through an additive SQLite migration and an explicit legacy-data backfill.

## Technical Context

- **Language/Runtime**: C# on .NET 10.
- **UI**: Blazor interactive server components; the dashboard is the room-selection surface.
- **Application style**: Existing four-project solution: App, Application, Domain, and Infrastructure.
- **Persistence**: EF Core with SQLite; application startup applies migrations.
- **External integration**: Hypothesis API v1 bearer-token requests. Verify identity through `GET /api/profile`, retrieve joined groups from `GET /api/profile/groups`, and search annotations with the chosen group ID.
- **Authentication**: Existing single local learner and server-side Hypothesis API token from configuration/user secrets; no new login flow.
- **Testing**: Existing xUnit test projects. Application service tests use SQLite in-memory; add focused sync, room isolation, and UI/API coverage.
- **Performance**: Meet the spec's 30-second availability target and dashboard room identification target of 10 seconds.
- **Scale**: Personal-learning MVP; no multi-tenant identity changes.
- **Data boundaries**: Keep credentials server-side. Never log tokens or annotation text. A sync request must be scoped to one current joined group.
- **Migration constraint**: Existing vocabulary has no source group field. Migration adds a temporary legacy marker; startup assigns legacy rows to the configured existing group when available, otherwise preserves them under an explicit legacy/unassigned identity.
- **Unknowns**: None blocking. Hypothesis group-list endpoint and response fields are verified against the upstream service implementation and functional tests.

## Constitution Check

No `.specify/memory/constitution.md` or project constitution is present. Apply these gates based on the feature spec and repository conventions:

- **Scope**: Pass — group discovery, individual synchronization, and group-scoped practice only.
- **Privacy/security**: Pass with implementation gate — preserve server-only bearer token; sync only a group returned by membership discovery; do not expose credentials to the browser.
- **Data integrity**: Pass with implementation gate — room-scoped uniqueness and reconciliation; failed sync does not deactivate entries; historical attempts retain snapshots.
- **Testability**: Pass — service, persistence, route, and component behaviors have deterministic acceptance tests.
- **Compatibility**: Pass with implementation gate — additive migration and idempotent legacy-data assignment; existing session history remains readable.
- **Unresolved clarifications**: None.

## Phase 0: Research

Completed in [research.md](./research.md). Decisions cover the joined-group endpoint, room identity, vocabulary ownership, migration/backfill, sync failure behavior, and room context across practice.

## Phase 1: Design & Contracts

- Data entities and transition rules: [data-model.md](./data-model.md).
- Dashboard, room-scoped vocabulary/practice, and Hypothesis integration boundary: [contracts/hypothesis-room-api.md](./contracts/hypothesis-room-api.md).
- End-to-end manual validation and test commands: [quickstart.md](./quickstart.md).

### Design Summary

1. Add a persisted Hypothesis room keyed by the provider's group ID and storing its displayed name, membership state, and last room-specific sync result.
2. Add group ownership to annotation and vocabulary records; enforce vocabulary deduplication by learner, group, and normalized text. Keep the same word independently available in multiple groups.
3. Keep the Hypothesis connection/token configuration learner-wide, but move sync result and last-success timestamps to each room.
4. Add a membership-discovery operation that verifies `GET /api/profile` returns an authenticated `userid` before reading `/api/profile/groups`. Hypothesis can return an empty groups array for an unauthenticated request, so profile validation is required to distinguish a real empty membership list from a bad token. Do not silently include the special world/public group as a joined room unless the membership endpoint returns it as a membership.
5. Add room-scoped synchronization. Check the requested group against the refreshed joined-group list before searching it. Reconcile stale entries only within that group, and never mutate vocabulary on a failed or partial retrieval.
6. Render a dashboard card per joined group with identity, word count, sync status, and separate Sync, Vocabulary, and Practice actions. Do not add a bulk-sync action.
7. Carry group ID through vocabulary list/update and practice routes and validate that every selected practice entry belongs to that group. Persist the group on new practice sessions; leave older sessions readable with a null/legacy scope.
8. Add an additive migration and idempotent startup backfill for existing unscoped vocabulary and annotations. If `Hypothesis:GroupId` is configured, map legacy entries to it; otherwise retain them under a visible legacy/unassigned scope rather than deleting or merging them.

## Phase 2: Implementation Work Areas

1. **Domain and persistence**: room entity; room-specific keys/indexes; group fields on annotations, entries, and sessions; migration/backfill.
2. **Hypothesis adapter and application services**: list joined groups, map group identity, validate chosen group, perform isolated per-room reconciliation and sync status tracking.
3. **Application contracts and host routes**: room list/sync requests, required room scoping for vocabulary, and a per-room sync route; remove the previous implicit configured-group sync route to prevent accidental sync without room selection.
4. **Dashboard and feature pages**: display room cards and sync feedback; pass selected room through vocabulary and practice.
5. **Automated validation**: cover membership empty/error, isolated room sync and status, duplicate words across groups, failed/empty sync behavior, migration/backfill, and group-scoped practice.
6. **Manual validation**: follow [quickstart.md](./quickstart.md).

## Agent Context

No `.specify` planning setup script, plan template, constitution, or agent-context update script exists in this workspace. The feature directory was resolved from `.specify/feature.json`; repository conventions and the preceding feature artifacts were used as the available templates. No agent context file was modified.

## Post-Design Constitution Re-check

- **Scope gate**: Pass. The design has no all-room sync or membership-management feature.
- **Privacy/security gate**: Pass. Tokens remain server-side; sync is limited to the selected currently joined group.
- **Data integrity gate**: Pass. Room-scoped uniqueness and reconciliation preserve other rooms; failed sync preserves last successful words.
- **Compatibility gate**: Pass with rollout requirement. Existing data remains intact and receives a deterministic room scope when a configured group is available, with a retained legacy identity otherwise.
- **Testing gate**: Pass. All core behavior is verifiable with service-level SQLite tests and component/route tests.
- **Unresolved clarification gate**: Pass. No unresolved specification questions remain.

## Complexity Tracking

No constitution violations or unjustified architectural additions. The data migration and membership lookup are required to keep room boundaries and existing user data correct.