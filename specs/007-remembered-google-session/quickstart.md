# Quickstart: Validate Remembered Google Sign-In

## Prerequisites

- .NET 10 SDK and restored repository dependencies.
- Google OAuth client configuration and a registered local `/signin-oidc` callback for a full OIDC test, or the app's Development-only local identity flow when credentials are not configured.
- A test browser profile where cookies can be inspected/cleared; use a separate profile to test account isolation.

## Run the application

From the repository root, start the app using the configured HTTPS profile:

```powershell
dotnet run --project src/TypingNeko.App/TypingNeko.App.csproj --launch-profile https
```

Open the HTTPS URL printed by the app. If needed, trust the local ASP.NET Core development certificate with `dotnet dev-certs https --trust`.

## Automated validation

```powershell
dotnet test tests/TypingNeko.App.Tests/TypingNeko.App.Tests.csproj
```

Expected: authentication tests verify a persistent cookie with the fixed expiration, invalid/expired tickets denied, sign-out clears the cookie, and a subsequent authenticated identity cannot access another workspace. The exact test cases should follow the contract in [remembered-google-sign-in.md](contracts/remembered-google-sign-in.md).

## Manual end-to-end scenarios

1. Sign in with Google (or the local Development identity) and verify the app opens the expected workspace.
2. Inspect the `TypingNeko.Auth` response cookie: it must be HTTP-only, secure on HTTPS, and have a browser expiration approximately 30 days from sign-in. Do not copy its value into logs or issue reports.
3. Close the tab and reopen the same app URL in the same browser profile. Expected: the same workspace opens without another Google prompt.
4. Close and reopen the browser, then return to the app with its cookie retained. Expected: the same workspace opens without another Google prompt.
5. Leave the ticket valid but inactive and return before its 30-day absolute expiry. Expected: access continues; ordinary inactivity does not invalidate the ticket.
6. Sign out using the app's sign-out action. Reopen a protected page. Expected: protected data is not shown and Google sign-in is required. Select a different Google account and verify that only the second account's workspace is loaded.
7. Clear the authentication cookie or present an expired/invalid cookie. Expected: protected access fails closed and the app provides a sign-in path.
8. In a non-production test environment with controlled time, advance past the ticket's 30-day expiry. Expected: the cookie no longer grants access, even if the learner was active before expiry.

## Expected policy boundary

The 30-day lifetime is absolute and is not renewed by activity. Local sign-out ends the TypingNeko session; Google-side revocation during an existing local session is not detected by this feature. See [data-model.md](data-model.md) for ticket lifecycle and [remembered-google-sign-in.md](contracts/remembered-google-sign-in.md) for the application behavior contract.
