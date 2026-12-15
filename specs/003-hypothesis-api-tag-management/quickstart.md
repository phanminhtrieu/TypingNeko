# Quickstart Validation: Google Sign-In, Hypothesis API, and Tag Management

## Prerequisites

- .NET 10 SDK and the existing SQLite or PostgreSQL setup.
- A Google Cloud OAuth client configured for a web application, with exact local and production HTTPS redirect URIs registered.
- Google OAuth client ID and secret stored in local User Secrets/deployment secrets; never commit them.
- A Hypothesis account/API credential and a joined room containing `vocab` and custom-tagged highlights.
- For a database with pre-authentication learner data, configure `Google:LegacyDataOwnerEmail` to the intended owner's Google email before public launch; after successful ownership binding, remove that bootstrap setting.
- Production HTTPS and a persistent, access-restricted Data Protection key ring protected with a certificate. Provide `DataProtection:KeysPath`, `DataProtection:CertificatePath`, and `DataProtection:CertificatePassword` via the deployment's volume/secrets. The public deployment must not run with Google OAuth secrets or Hypothesis credentials in checked-in config.

## Configure and run locally

From the repository root, store `Authentication:Google:ClientId` and `Authentication:Google:ClientSecret` in User Secrets or deployment secrets, then run:

```powershell
dotnet restore TypingNeko.slnx
dotnet run --project src/TypingNeko.App/TypingNeko.App.csproj
```

Register the exact local HTTPS URL ending in `/signin-oidc` and the production HTTPS callback URL in the Google OAuth client. Open the app and complete Google sign-in, then enter the Hypothesis key in Settings. Remove any legacy `Hypothesis:ApiToken` setting after reconnecting; it is not a fallback.

## Automated validation

```powershell
dotnet test TypingNeko.slnx
```

Use stub OIDC/authentication handlers and Hypothesis HTTP handlers with SQLite in-memory databases. Tests must not require live Google/Hypothesis credentials or log secrets.

## Scenario 1: Public access and Google login

1. Open a protected route in a fresh browser session.
2. Verify the app redirects/challenges for Google sign-in and returns safely after successful authentication.
3. Sign out and revisit the protected route.

**Expected**: No learner data or mutating action is available without a valid Google session. Sign-out ends the TypingNeko session and protected routes require sign-in again.

## Scenario 2: First-user connection and practice

1. Sign in with Google and verify a private workspace is created.
2. Enter a valid Hypothesis key and verify the Hypothesis account identity appears without revealing any part of the key.
3. Configure a custom tag, sync a joined room, and complete a practice session.

**Expected**: The journey is Google sign-in → personal Hypothesis connection → tag/room practice, all within the signed-in workspace.

## Scenario 3: Cross-user isolation

1. Authenticate test user A and create a connection, tag, room vocabulary, and practice result.
2. Authenticate test user B in a separate session and create different data.
3. Attempt to access A's resource IDs from B's session, including through existing API routes.

**Expected**: B sees only B's data; cross-user reads and mutations are denied. Changing or supplying a learner ID cannot switch workspaces.

## Scenario 4: Google identity stability

1. Authenticate using a test identity with a stable `sub` and email.
2. Sign in again with the same `sub` but a changed verified email.

**Expected**: The same workspace is loaded. A different `sub` creates a different workspace even if display email text is similar.

## Scenario 5: Legacy data ownership migration

1. Use a disposable database containing the existing fixed learner's rooms, vocabulary, and practice history.
2. Configure the legacy owner email and authenticate with the corresponding verified Google account.
3. Authenticate with a second Google account and try the same legacy resource IDs.
4. Repeat on a database without a configured legacy owner.

**Expected**: Only the explicitly designated verified owner receives the legacy workspace. Other users cannot see it. Without a configured owner, old data stays inaccessible and is not assigned to the first arbitrary user.

## Scenario 6: Hypothesis credential lifecycle and sync

1. As an authenticated user, connect a valid key, try an invalid replacement, then disconnect.
2. Verify local vocabulary and practice history remain after disconnect; reconnect and sync a room.
3. Configure two tags, including mixed-case Hypothesis tag variants, and test duplicate annotations and a failed later result page.

**Expected**: Failed replacement preserves the previous key; disconnect stops Hypothesis requests but keeps data. Matching is case-insensitive, duplicates are not created, complete sync reconciles only the selected room, and incomplete retrieval preserves prior entries.

## Scenario 7: Provider migrations and restart

1. Apply SQLite and PostgreSQL migrations to existing and fresh databases.
2. Restart with the Data Protection key ring present, then test a disposable environment without the key ring.

**Expected**: Existing records are preserved and assigned only through the legacy-owner flow; new workspaces are isolated. Protected Hypothesis credentials work with the key ring. Missing keys fail closed and require that user to reconnect without exposing ciphertext/plaintext.
