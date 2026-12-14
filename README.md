# TypingNeko

A .NET 10 and Blazor typing practice app for English vocabulary imported from one specific Hypothesis group tagged `vocab`.

## Run

```powershell
dotnet restore TypingNeko.slnx
dotnet run --project src/TypingNeko.App/TypingNeko.App.csproj
```

Open the HTTPS URL printed by ASP.NET Core.

## Configure Hypothesis

Create a Hypothesis API token with permission to read annotations in the selected group:

```powershell
dotnet user-secrets init --project src/TypingNeko.App/TypingNeko.App.csproj
dotnet user-secrets set "Hypothesis:ApiToken" "YOUR_TOKEN" --project src/TypingNeko.App/TypingNeko.App.csproj
dotnet user-secrets set "Hypothesis:GroupId" "YOUR_GROUP_PUBLIC_ID" --project src/TypingNeko.App/TypingNeko.App.csproj
```

Use only the Hypothesis group's public ID, for example `abc12345`. Do not configure a public-room ID or Blackboard URL. The sync refuses to run until both values are configured.

In that Hypothesis group, highlight a word and add the tag `vocab`. Then open TypingNeko and use **Sync from Hypothesis**.

## Test

```powershell
dotnet test TypingNeko.slnx
```

## Data

The MVP stores data in `src/TypingNeko.App/Data/typingneko.db`. Hypothesis credentials are read from configuration and should not be committed.
