# Research: Google Sign-In, Hypothesis API, and Tag Management

## Decisions

### Google authentication and user identity

- **Decision**: Use Google's OpenID Connect sign-in with a server-side authorization-code flow and an application session cookie. Accept any successfully authenticated Google account as a new TypingNeko user. Use Google's stable `sub` claim as the unique identity key; email and display name are profile attributes only. Request only identity scopes needed for sign-in and do not request Google API access.
- **Rationale**: The app will be publicly reachable and the user selected access for any Google account. Server-side OIDC keeps the client secret and code exchange on the backend, while the stable subject safely links the user even if their email changes. Google explicitly warns not to use email as the unique identifier and recommends validated server-side identity tokens.
- **Alternatives considered**: A single allow-listed Google account would keep a one-user architecture but does not match the user's selection of any Google account. A local app password adds a password-storage and reset feature and is not needed when Google sign-in is required.

### Authorization and workspace isolation

- **Decision**: Require an authenticated Google session for every application page and endpoint that reads or changes learner information. Derive the learner/workspace from the authenticated `sub` claim on the server; ignore or remove caller-supplied learner IDs. Every Hypothesis connection, tag list, room, vocabulary entry, session, and result is scoped to that learner. New Google identities create separate workspaces.
- **Rationale**: Current routes accept a learner ID or use a fixed learner, and the app has no authentication middleware. Authentication without server-side ownership checks would not protect users from cross-account data access.
- **Alternatives considered**: Hiding Settings while leaving data/API routes public is insufficient. A shared connection or shared vocabulary for all Google users defeats the requested private account flow.

### Legacy single-user data transfer

- **Decision**: Existing unscoped profile data is assigned only to a specifically configured, verified Google identity. Provide a one-time `Google:LegacyDataOwnerEmail` deployment setting to identify the intended owner during first sign-in; require a verified matching Google email before binding that account's immutable `sub` to the legacy learner, then remove/disable the bootstrap setting. Do not assign legacy data to the first arbitrary Google sign-in. If the setting is absent, keep legacy data inaccessible to new users while allowing each user to create a clean workspace; operators can configure the owner mapping before deployment to preserve access.
- **Rationale**: The current app creates a fixed learner and stores data without a user identity. Public signup must not let an arbitrary user claim the existing vocabulary, Hypothesis connection, or practice history. Google email is suitable only as a one-time verified bootstrap selector; the stored stable identity must be `sub`.
- **Alternatives considered**: Automatically assigning old data to the first account is vulnerable to account preemption. Leaving old data mapped to a global/default learner risks data leakage. Deleting legacy data violates preservation expectations.

### Google/OIDC session and deployment configuration

- **Decision**: Configure the Google client ID and client secret through environment/secret storage, register exact local and production callback URIs, require HTTPS and secure, HTTP-only session cookies, validate OIDC state/nonce and issuer/audience/signature via the framework handler, and implement local application sign-out. Do not store Google access/refresh tokens because the app only needs identity.
- **Rationale**: Google requires registered redirect URIs, recommends using a pre-written library, and documents state validation. ASP.NET Core recommends a confidential server-side OIDC code-flow client with PKCE and cookie authentication; the existing Blazor app is server-rendered and can retain the trusted backend boundary.
- **Alternatives considered**: A client-side implicit flow would expose token handling to the browser. Custom protocol handling would duplicate security-sensitive framework behavior.

### Hypothesis credential management

- **Decision**: Each Google workspace has its own Hypothesis credential. Verify credentials against the authenticated Hypothesis profile before connect or replacement. Store only an authenticated-encrypted protected value in that workspace's connection; use ASP.NET Core Data Protection with durable, access-restricted keys and appropriate at-rest protection. Build outbound authorization per request. Disconnect clears that user's credential without affecting their TypingNeko session or history.
- **Rationale**: The app is multi-user, so a single global Hypothesis token would share one user's account across all Google users. The existing profile check can be reused. Durable key storage is required to decrypt credentials after restarts.
- **Alternatives considered**: Configuration-only credentials are global and cannot satisfy independent per-user login/connect flows. Plaintext credential persistence is rejected.

### Tag storage and defaults

- **Decision**: Keep each learner's tag list in that learner's settings with null meaning uninitialized and defaulting once to `vocab`; an explicit `[]` remains empty. Trim labels, compare case-insensitively, enforce a maximum of 100 characters and uniqueness, and use any-match semantics.
- **Rationale**: Every new workspace should preserve the existing default practice behavior without re-seeding a tag after the user deletes the final tag.

### Hypothesis tag search behavior

- **Decision**: Search all annotations for the single selected room, retrieve every page, and filter tags locally using trimmed case-insensitive comparison. Do not rely on undocumented remote tag-query case behavior or repeated-tag OR/AND semantics. If any page fails, do not reconcile. Only qualifying annotation data is persisted.
- **Rationale**: The official reference pages retrieved during planning do not document tag-filter case behavior or repeated-tag semantics; full room-scoped retrieval is the evidence-based way to honor the spec. Private annotation content remains server-side.
- **Tradeoff**: Full room search uses more bandwidth and may take longer than the current `vocab`-filtered query. Validate the existing sync target with representative room sizes; preserve last successful data on incomplete paging.

### Room-scoped reconciliation and history

- **Decision**: Reconcile only the selected room after complete retrieval. Deactivate rather than delete entries that no longer match; retain practice attempts, session snapshots, and all other rooms unchanged.
- **Rationale**: Existing synchronization is room-scoped and already preserves history on successful reconciliation and failures.

## Repository facts used

- .NET 10 Blazor server-interactive app; xUnit tests use SQLite in-memory and stub HTTP handlers.
- Current app uses a fixed learner ID; API routes are not protected by an authentication policy and some accept a caller-supplied learner ID.
- Hypothesis API adapter mutates `HttpClient.DefaultRequestHeaders.Authorization`, searches with literal `tag=vocab`, and paginates at 200 rows.
- `HypothesisConnection` has identity/enabled state but no credential. Learner has a general settings JSON field.
- SQLite and PostgreSQL migrations are maintained separately. Startup applies migrations.
- No Spec Kit setup/template/constitution/agent-context scripts exist in this checkout; `.specify/feature.json` identifies the feature directory. Current branch is `dev`.

## Sources

- Repository source and existing specifications, including app startup/routes, Hypothesis client/service, database context, deployment Dockerfile, and tests.
- Google, [OpenID Connect](https://developers.google.com/identity/openid-connect/openid-connect): server flow, registered redirect URIs, state validation, verified identity claims, and the instruction to use `sub` rather than email as the account key.
- Microsoft Learn, [Configure OpenID Connect Web authentication in ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/configure-oidc-web-authentication): server-side confidential code flow with PKCE, cookie session, framework handler, fallback authorization policy, and sign-out.
- Microsoft Learn, [Configure ASP.NET Core Data Protection](https://learn.microsoft.com/en-us/aspnet/core/security/data-protection/configuration/overview): durable Docker key storage, key repository access restrictions, key-at-rest protection, and application isolation.
- Hypothesis, [Using the API](https://h.readthedocs.io/en/latest/api/) and [API v1 reference](https://h.readthedocs.io/en/latest/api-reference/v1/): available public integration reference; tag-query case and multi-tag semantics were not documented in the retrieved content.
