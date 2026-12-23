# TypingNeko

A .NET 10 and Blazor typing practice app for English vocabulary imported from Hypothesis rooms tagged `vocab`.

## Run

```powershell
dotnet restore TypingNeko.slnx
dotnet run --project src/TypingNeko.App/TypingNeko.App.csproj
```

Open the HTTPS URL printed by ASP.NET Core.

## Configure Google sign-in

Create a Google OAuth client for a web application and register the production HTTPS redirect URI ending in `/signin-oidc` (and the exact localhost callback used for development). Supply `Authentication:Google:ClientId` and `Authentication:Google:ClientSecret` through User Secrets for development and deployment secrets in production. Do not commit either value.

Any Google account can create a private TypingNeko workspace. Each workspace owns its Hypothesis connection, tags, rooms, vocabulary, and practice history.

After sign-in, TypingNeko keeps its own protected, HTTP-only authentication cookie for up to 30 days. The expiration is fixed and is not extended by activity; ordinary inactivity does not require a new sign-in before that limit. Signing out ends the local TypingNeko session, and the next Google sign-in presents Google's account chooser so another account can be selected. Signing out of TypingNeko does not sign the browser out of Google or remove workspace data. Browser profile/session storage is not used as authentication authority, and TypingNeko does not retain Google access or refresh tokens.

### Preserve existing local data

Before exposing a database that already contains the legacy single-user workspace, set `Google:LegacyDataOwnerEmail` to that owner's Google email. Sign in with the matching verified Google account once to bind the legacy workspace to its stable Google identity, then remove the setting. Do not leave this bootstrap value configured after ownership binding. If it is not configured, existing legacy data remains inaccessible rather than being assigned to the first public sign-in.

## Configure Hypothesis

After signing in with Google, connect your own Hypothesis API key from Settings. The key must be able to read your profile, joined groups, and their annotations. TypingNeko verifies the key, protects it for your workspace, and never displays it again after submission.

The dashboard lists rooms returned for your authenticated Hypothesis account. Sync rooms individually from their dashboard cards; TypingNeko does not sync all rooms together. Select a room's Vocabulary or Practice action to keep words scoped to that room.

In a joined Hypothesis room, highlight a word and add one of your configured vocabulary tags (initially `vocab`), then sync that room from the dashboard. The legacy `Hypothesis:ApiToken` setting is not used as a fallback; remove it after connecting through Settings. The legacy `Hypothesis:GroupId` setting only supports assigning existing unscoped data during migration and does not trigger a sync.

## Test

```powershell
dotnet test TypingNeko.slnx
```

## Data

The app stores local-development data in `src/TypingNeko.App/Data/typingneko.db`; deployed instances can use PostgreSQL. Hypothesis credentials are stored per workspace as protected values. Production deployments must mount a durable, access-restricted directory and set `DataProtection:KeysPath` to it, plus provide `DataProtection:CertificatePath` and `DataProtection:CertificatePassword` so key-ring files are encrypted at rest. The certificate file must be provisioned through deployment secrets or a secret mount, not committed to the repository. Losing or changing the key ring invalidates existing authentication cookies and requires users to sign in again; it also requires affected users to reconnect their Hypothesis accounts.

## Deploy with Neon

The app uses SQLite for local development. When the `DATABASE_URL` or `NEKO_DB_DATABASE_URL` environment variable contains a Neon PostgreSQL URL, it switches to PostgreSQL and applies the PostgreSQL migrations at startup. The root `Dockerfile` is for Vercel's Container Runtime; set the Vercel project framework to **Container**, keep the project root at the repository root, and make sure the Neon integration provides its database URL to the Production environment.
