# Implementation Plan: Google Sign-In, Hypothesis API, and Tag Management

**Branch**: `dev`  
**Date**: 2026-12-15  
**Spec**: [spec.md](./spec.md)

## Summary

Make TypingNeko publicly usable with Google sign-in and private per-Google-user workspaces. Require an authenticated session before every learner operation; derive workspace ownership from Google's stable `sub` claim; let each user connect their own Hypothesis API credential; and maintain isolated rooms, tags, vocabulary, and practice history. Protect Hypothesis credentials using ASP.NET Core Data Protection with durable protected keys. Update room synchronization to retrieve complete selected-room results, apply the user's tags locally, and reconcile only after complete retrieval.

## Setup and Feature Resolution

The requested `.specify/scripts/powershell/setup-plan.ps1 -Json` script is absent from this checkout, as are the Spec Kit scripts/templates and `.specify/memory/constitution.md`. The active feature directory was resolved from `.specify/feature.json` as `specs/003-hypothesis-api-tag-management`; the current Git branch is `dev`. Existing feature plans and repository conventions provide the available plan format. No project constitution is available.

## Technical Context

- **Language/runtime**: C# on .NET 10.
- **UI**: Blazor server-interactive application; add Google sign-in/out actions and authenticated Settings page.
- **Authentication**: Google OpenID Connect authorization-code flow handled server-side with app session cookies; all application data endpoints require an authenticated principal. Google client credentials are secrets, and only identity scopes are needed.
- **Identity model**: Any Google account can create a private workspace. Store stable Google `sub` as the unique owner key; derive internal learner ID server-side and never trust caller-provided `learnerId`.
- **Application architecture**: Existing App, Application, Domain, Infrastructure, and Infrastructure.PostgresMigrations projects.
- **Persistence**: EF Core with SQLite locally and PostgreSQL in deployed configurations; startup applies provider-specific migrations.
- **Per-user data**: Each workspace owns its Hypothesis credential, tag list, rooms, vocabulary, sessions, and results; every query/update must enforce this ownership boundary.
- **Hypothesis integration**: Existing profile, groups, and paginated search operations. Each authenticated user connects a personal key. Retrieve all pages for one selected room, apply that user's tag matching locally, and do not reconcile until every page succeeds.
- **Credential handling**: Store each Hypothesis key as a protected Data Protection value. Persist the key ring across restarts/container replacement, restrict access to the app, and configure key-at-rest protection appropriate to the host. Do not log/render credentials or use the old global `Hypothesis:ApiToken` as a fallback.
- **Legacy-data bootstrap**: Existing fixed-learner data can be bound only to a designated Google account after verified identity matching. Use a one-time deployment setting `Google:LegacyDataOwnerEmail`, bind the stable `sub`, then remove the setting. Do not assign existing data to the first arbitrary Google user.
- **Testing**: Existing xUnit projects; application tests use SQLite in-memory and stub HTTP handlers; app tests use bUnit. Add authentication/session tests and cross-workspace isolation tests.
- **Performance**: Maintain the existing 30-second sync availability target. Full room pagination may retrieve more rows than the current filtered search; measure representative rooms and never reconcile incomplete results.
- **Unknowns**: No blocking design unknowns after the user selected public access for any Google account. Google OAuth client registration and deployment callback values are operator configuration steps.

## Constitution Check

No `.specify/memory/constitution.md` exists in this workspace. Apply these gates based on the feature spec and repository practices:

- **Scope**: Pass — Google sign-in, per-user private workspaces, individual Hypothesis connection/tag management, and existing room-by-room sync.
- **Privacy/security**: Pass with implementation gate — validate Google identity server-side, protect all routes by default, enforce workspace ownership in every service/query, use secure cookies/HTTPS, protect per-user Hypothesis credentials, and keep Data Protection keys durable.
- **Data integrity**: Pass — credentials are verify-before-store; failed sync does not reconcile; successful reconciliation affects only one room and one user; practice history is retained.
- **Compatibility**: Pass with migration gate — SQLite and PostgreSQL migrations/snapshots are updated; legacy data is assigned only to the configured verified owner; no cross-user/global fallback.
- **Testing**: Pass — acceptance tests cover anonymous denial, Google subject mapping, cross-user access denial, legacy data ownership, credential lifecycle, tags, sync, and migration.
- **Unresolved clarifications**: Pass — user selected any Google account can sign up; no blocking clarification remains.

## Phase 0: Research

Research decisions and sources are documented in [research.md](./research.md). They cover Google OIDC identity and stable `sub`, access policy for public sign-up, data isolation, a safe legacy-data owner transfer, protected per-user Hypothesis credentials, and complete room-scoped tag filtering.

## Phase 1: Design & Contracts

- Workspace ownership, identity fields, tags, and data migration rules: [data-model.md](./data-model.md).
- Google authentication, authorization, Hypothesis connection, and tag/sync behavior: [contracts/google-auth-and-hypothesis.md](./contracts/google-auth-and-hypothesis.md).
- Provider configuration and automated/manual test scenarios: [quickstart.md](./quickstart.md).

### Design Summary

1. Configure a server-side Google OIDC confidential client with code flow, PKCE where supported, framework state/nonce/token validation, secure cookie session, and sign-in/sign-out actions. Store OAuth client secrets only in deployment secrets.
2. Require authentication by default for Blazor pages and all minimal API routes; explicitly allow only authentication callbacks, safe sign-in/error pages, and public static assets. Protect API mutations against CSRF as required by the cookie session.
3. Use Google `sub` as the unique external identity. Create or retrieve the learner workspace after OIDC validation. Resolve all application service calls to that workspace from the authenticated principal; remove `learnerId` as a caller-selectable parameter and add ownership constraints to every room, vocabulary, practice, and progress query.
4. Add nullable unique `GoogleSubject` and account profile fields to Learner. Map existing fixed-learner data only after the verified email matches the one-time `Google:LegacyDataOwnerEmail`; bind stable `sub` and disable/remove the bootstrap setting. Keep legacy data inaccessible otherwise.
5. Extend each learner's HypothesisConnection with a protected credential and connection timestamps. Verify profile identity before commit/replacement. Use per-request authorization (not shared default headers), clear only that user's credential on disconnect, and retain their local workspace data.
6. Configure a persistent protected Data Protection key ring for deployed containers. If a user's key cannot be decrypted, fail closed, present reconnect guidance, and do not leak the protected value.
7. Store each workspace's tags in learner settings with null meaning one-time default `vocab`, and `[]` meaning intentionally empty. Validate and normalize per specification.
8. Retrieve all annotations for exactly one selected room, complete pagination, apply only the current learner's configured tags locally, deduplicate annotations and normalized terms, then reconcile only the selected room. Failed or incomplete retrieval changes no active vocabulary.
9. Keep Google identity, Hypothesis credentials, rooms, vocabulary, and practice history strictly per workspace. Never reuse global configuration credentials or data across users.

## Phase 2: Implementation Work Areas

1. **Authentication configuration**: register Google OIDC, secure session cookie, sign-in/sign-out, default authorization policy, callback/error routes, local/deployment secret configuration, and exact redirect URI documentation.
2. **Identity and authorization**: add stable Google subject ownership; create workspace-on-first-login; derive learner ID from claims; protect Blazor routes and minimal APIs; remove client-selected learner identifiers; apply ownership constraints in application services and persistence operations.
3. **Legacy data migration**: bind the fixed learner to a configured verified legacy owner, preserve all dependent room/vocabulary/practice records, prevent arbitrary first-user claims, and test the no-owner fallback.
4. **Credential protection and verification**: persist protected per-user Hypothesis keys; configure durable protected key ring; create connect/replace/disconnect application services; verify before commit; use request-scoped Authorization; prevent stale credentials after logout/disconnect.
5. **Tag management**: initialize one default tag for each workspace, distinguish null from explicit empty, implement add/edit/delete and validation, and keep settings workspace-scoped.
6. **Hypothesis sync and practice isolation**: use the authenticated user's own key and tags; retrieve complete pages for a selected room; locally filter/deduplicate; reconcile one user's selected room only after full success; enforce ownership for vocabulary and sessions.
7. **UI and contracts**: add Google entry/sign-out UI; post-login connect prompt and Settings page; display account connection status, tag editor, safe errors, and clear credentials after submit; preserve local vocabulary/history while disconnected.
8. **Automated validation**: test unauthenticated denial on every data route; OIDC subject mapping and changed-email stability; cross-user query/update/session isolation; legacy-owner bootstrap; credential verification/replacement/disconnect; tag defaults/validation; pagination failure and room isolation; migrations on SQLite/PostgreSQL; UI secret non-rendering.
9. **Deployment and manual validation**: register Google OAuth client and redirect URIs, supply secrets, configure persistent protected Data Protection keys and `Google:LegacyDataOwnerEmail` if needed, then follow [quickstart.md](./quickstart.md).

## Agent Context

No agent-context update script, `AGENTS.md`, or Copilot instruction file was found in the repository. No agent context file was updated.

## Post-Design Constitution Re-check

- **Scope gate**: Pass. Public sign-in and isolated workspaces are now explicitly in scope; multi-account Hypothesis connections within a single workspace remain out of scope.
- **Privacy/security gate**: Pass with mandatory implementation requirements. OIDC is server-side; app routes are authenticated by default; all data is owner-scoped; Hypothesis keys are protected; public requests cannot access another workspace.
- **Data integrity gate**: Pass. Legacy ownership is explicit and verified; credentials are verified before storage; room sync reconciles only after complete retrieval; histories remain retained.
- **Compatibility gate**: Pass with migration requirements. Existing data remains preserved and is assigned only to a designated verified Google user; fresh sign-ups receive isolated workspaces.
- **Testing gate**: Pass. Authentication, authorization, per-user data boundaries, migration, credentials, tags, sync, and UI states have deterministic validation scenarios.
- **Unresolved clarification gate**: Pass. User selected public sign-up for any Google account.

## Complexity Tracking

Google OIDC, authorization, per-user isolation, and the legacy ownership transfer are essential to safely making this existing single-user app public. Provider-specific migrations and durable credential-protection keys are required by the repository's SQLite/PostgreSQL deployment model.
