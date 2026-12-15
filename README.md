# TypingNeko

A .NET 10 and Blazor typing practice app for English vocabulary imported from Hypothesis rooms tagged `vocab`.

## Run

```powershell
dotnet restore TypingNeko.slnx
dotnet run --project src/TypingNeko.App/TypingNeko.App.csproj
```

Open the HTTPS URL printed by ASP.NET Core.

## Configure Hypothesis

Create a Hypothesis API token with permission to read your profile, joined groups, and their annotations:

```powershell
dotnet user-secrets init --project src/TypingNeko.App/TypingNeko.App.csproj
dotnet user-secrets set "Hypothesis:ApiToken" "YOUR_TOKEN" --project src/TypingNeko.App/TypingNeko.App.csproj
```

The dashboard lists rooms returned for your authenticated Hypothesis account. Sync rooms individually from their dashboard cards; TypingNeko does not sync all rooms together. Select a room's Vocabulary or Practice action to keep words scoped to that room.

In a joined Hypothesis room, highlight a word and add the tag `vocab`, then sync that room from the dashboard. The legacy `Hypothesis:GroupId` setting is optional and is used only to assign existing unscoped local vocabulary during migration; it does not trigger a sync.

## Test

```powershell
dotnet test TypingNeko.slnx
```

## Data

The MVP stores data in `src/TypingNeko.App/Data/typingneko.db`. Hypothesis credentials are read from configuration and should not be committed.

## Deploy with Neon

The app uses SQLite for local development. When the `DATABASE_URL` or `NEKO_DB_DATABASE_URL` environment variable contains a Neon PostgreSQL URL, it switches to PostgreSQL and applies the PostgreSQL migrations at startup. The root `Dockerfile` is for Vercel's Container Runtime; set the Vercel project framework to **Container**, keep the project root at the repository root, and make sure the Neon integration provides its database URL to the Production environment.
