# Google Authentication and Hypothesis Workspace Contract

## User journey

1. A visitor opens the public app and selects **Sign in with Google**.
2. Google authenticates the person and returns them to the app through the registered HTTPS callback.
3. The app establishes its own authenticated session and loads or creates the workspace for the stable Google account subject (`sub`).
4. A first-time learner enters a personal Hypothesis API credential. TypingNeko verifies it and stores it protected for this workspace.
5. The learner manages tags, synchronizes a selected room, and practices. All records remain scoped to this Google-owned workspace.
6. Signing out ends the TypingNeko session; it does not remove the Hypothesis connection or practice data.

## Google sign-in

- Google provides authentication only. TypingNeko never asks for or receives the user's Google password.
- Use a server-side OpenID Connect authorization-code flow with the framework's validation of issuer, audience, signature, nonce, and state. Use the stable `sub` claim as the account key; email is not a unique identifier.
- Request only identity scopes required for sign-in and account display. Do not request Google API permissions or retain Google access/refresh tokens.
- Store `Authentication:Google:ClientId` and `Authentication:Google:ClientSecret` in User Secrets/deployment secrets, not checked-in configuration. Register the exact HTTPS callback URL (`/signin-oidc`) for each local and production app origin.
- Create a secure, HTTP-only application session cookie. Require authentication for all app pages and data endpoints; only sign-in callbacks, sign-in/error pages, and intentionally public static assets may be anonymous.
- Provide a visible sign-in/sign-out action and distinguish sign-in failure from a missing Hypothesis connection.

## Workspace and authorization

- Each successfully authenticated Google `sub` maps to exactly one Learner Workspace.
- Every service operation resolves the learner ID from the server-authenticated principal. Callers cannot select a different learner by supplying an ID.
- Enforce learner ownership for room discovery/sync, vocabulary search/update, tag mutations, practice start, session history, progress, and results.
- No query, update, count, or sync may reveal or alter another workspace's records. An unauthorized cross-workspace request returns a generic not-found or forbidden result without data.
- New Google accounts may create workspaces. There is no global/shared Hypothesis token, tag list, or practice dataset.
- Existing single-user data is assigned only to a specifically configured verified legacy owner; if unbound, it stays inaccessible rather than being claimed by the first arbitrary Google user.

## Hypothesis connection

### Connect or replace

- Input: Hypothesis API credential submitted after Google sign-in through the HTTPS server-interactive Settings flow.
- Verify by requesting the Hypothesis profile and requiring a non-empty Hypothesis identity before storing or replacing the credential.
- Protect the credential at rest with application Data Protection and use it only in server-side Hypothesis requests.
- A failed replacement leaves that learner's previous connection active. Credentials never appear in page output, response DTOs, URLs, telemetry, or logs. Clear the input after each attempt.

### Disconnect

- Clear the signed-in learner's protected Hypothesis credential and disable sync. Do not modify their Google session, vocabulary, tags, rooms, or practice history.
- Do not revoke the key at Hypothesis; explain that revocation is managed by the learner at Hypothesis.

## Tag management

- Tags are private to the signed-in workspace. Add/edit/delete validates trimmed non-empty labels up to 100 characters and case-insensitive uniqueness.
- Existing learners and new workspaces initialize to `vocab` once. An explicit empty list remains empty.
- Local annotation matching is case-insensitive and uses any-match semantics. A tag change takes effect for each room after that room's next complete successful sync.

## Room sync and practice

- Use the signed-in learner's Hypothesis connection and one explicitly selected joined room.
- Retrieve all pages for that room, filter annotations locally against that learner's configured tags, then reconcile only that room after complete success.
- A failed/incomplete retrieval preserves the last successful vocabulary in that room. Other learners and rooms remain unchanged.
- Practice and history APIs derive learner ownership from the session; they do not accept caller-selected `learnerId` values.

## Legacy data bootstrap

- Before public launch with an existing database, configure `Google:LegacyDataOwnerEmail` to the intended current owner's Google email.
- A sign-in may bind the legacy learner only after Google identity validation and verified email equality. Persist the stable `sub`, then remove the bootstrap setting. Do not expose old rows to any other signed-in user.
- If no legacy data exists, new users can create workspaces without a bootstrap owner setting. If legacy records exist and no owner is designated, keep those records inaccessible until an operator configures a verified owner mapping.

## Error distinctions

- Anonymous visitor: challenge to Google sign-in; no workspace data returned.
- Google callback or validation failure: safe authentication error; no workspace session created.
- Signed-in Google user with no Hypothesis connection: show connect guidance; local workspace remains private.
- Invalid Hypothesis key: show verification error without replacing an existing valid connection.
- Signed-in user requesting another workspace's resource: deny without revealing whether that resource exists.
- Hypothesis sync failure or incomplete paging: preserve that user's last successful room vocabulary.
