# Research: Remembered Google Sign-In

## Decisions

### Persistence mechanism and expiration

- **Decision**: Use the existing server-side ASP.NET Core authentication cookie, not browser `sessionStorage` and not client-side storage of profile data or credentials. Issue it as a persistent, HTTP-only, secure-in-production cookie with a fixed 30-day absolute authentication-ticket lifetime from successful sign-in. Disable sliding renewal so activity does not silently extend the maximum lifetime. Ordinary inactivity has no separate shorter expiry; after 30 days, require Google sign-in again.
- **Rationale**: Browser `sessionStorage` is tab-scoped and does not provide continuity after closing the tab. ASP.NET Core's persistent cookie is designed to survive browser restarts, while its protected ticket remains the authority for access. A fixed expiry directly defines the requested timeout boundary and avoids indefinite extension through sliding expiration.
- **Alternatives considered**: `sessionStorage` cannot meet the close-tab/browser requirement and client-stored profile data is not authentication. A sliding persistent cookie would keep active users signed in indefinitely without satisfying the explicit security-expiration requirement. Storing Google refresh tokens is unnecessary because the app uses Google only for sign-in and creates its own authenticated session.

### OIDC challenge, local development, and account selection

- **Decision**: Mark the Google OIDC challenge authentication properties persistent and give the issued application cookie the same 30-day absolute lifetime. Apply equivalent persistent properties to the Development-only local sign-in path. On a fresh Google challenge following local sign-out, request the Google account chooser so the user can select a different account.
- **Rationale**: Persistence is determined when the authentication ticket is issued; enabling persistence only in cookie options is insufficient. Applying the same policy to development prevents environment-specific behavior. Google authentication can remain active in the browser after TypingNeko local sign-out, so an account chooser makes switching deliberate.
- **Alternatives considered**: Globally signing out of Google would affect unrelated sites and is not required for local TypingNeko sign-out. Silently challenging Google can immediately authenticate the previously selected account and frustrate a user trying to switch identities.

### Sign-out and revocation boundary

- **Decision**: Local TypingNeko sign-out deletes the application cookie; a sign-in is also ended when its fixed 30-day ticket expires or becomes cryptographically invalid. Do not retain Google access/refresh tokens or add a server-side session registry for this feature. Google-side account revocation/disablement is not observed during an already-issued local session; it is observed only when a future Google authentication is attempted.
- **Rationale**: The app's existing identity contract deliberately requests identity scopes only, saves no Google tokens, and uses the validated Google `sub` to create its own local session. Continuous provider-side revocation would require an additional protocol/token lifecycle or server-side revocation integration not present in the feature request. Local logout and a bounded cookie lifetime provide explicit, testable termination behavior without expanding into Google API authorization.
- **Alternatives considered**: A server-side session registry would enable per-session revocation but adds persistence, per-request validation, and operational lifecycle complexity. Saving Google refresh tokens to check provider state is unnecessary and expands sensitive credential handling.

### Cookie security and Data Protection

- **Decision**: Preserve the existing HTTP-only, `SameSite=Lax`, secure-in-production cookie properties and current ASP.NET Core Data Protection. Require the existing production key ring to remain durable and consistent across restarts/instances; ensure its app name, key protection, and deployment configuration remain unchanged. Logout must clear the cookie, and malformed, expired, or undecryptable cookies must fail closed.
- **Rationale**: Persistent cookies rely on the same Data Protection keys to validate across restarts and instances. The repository already persists keys under a configurable directory and requires production key protection; deployment durability is therefore a prerequisite for useful remembered sessions.
- **Alternatives considered**: Browser-readable authentication data is rejected because it exposes identity state to script. A new session database is unnecessary for fixed-expiration tickets under this policy.

## Repository facts

- The app is a .NET 10 Blazor server-interactive application with Google OIDC authorization-code flow and PKCE in `src/TypingNeko.App/Program.cs`.
- `TypingNeko.Auth` is HTTP-only, uses `SameSite=Lax`, is secure in production, and has `SlidingExpiration = true`; `ExpireTimeSpan` and persistent sign-in properties are not set explicitly.
- `/auth/login` creates an OIDC challenge or a local Development identity. `/auth/logout` clears only the local cookie. The app saves no Google tokens and identifies workspaces by the validated Google `sub` claim.
- ASP.NET Core cookie authentication uses Data Protection; configured key-ring path and protection are set in `Program.cs`. Production README guidance requires a durable protected key directory.
- The current `GoogleAuthenticationTests` test logout using header-based test authentication rather than a real cookie issuance and reuse flow. `TestWebApplicationFactory` replaces the application's default schemes.
- The project constitution file is still an unfilled template, so it establishes no ratified project gates. Existing authentication contract, security configuration, and test practices are used as constraints instead.

## Sources

- Microsoft Learn, [Use cookie authentication without ASP.NET Core Identity](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/cookie?view=aspnetcore-10.0): `AuthenticationProperties.IsPersistent` persists the cookie across browser sessions; persistent cookies require explicit consent; `ExpiresUtc` provides absolute expiration; cookie sign-out removes the cookie; a persistent cookie still uses Data Protection.
- Microsoft Learn, [AuthenticationProperties.IsPersistent](https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.authentication.authenticationproperties.ispersistent?view=aspnetcore-10.0): defines persistent authentication behavior.
- Microsoft Learn, [Configure OpenID Connect Web authentication in ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/configure-oidc-web-authentication?view=aspnetcore-10.0): recommends a confidential server-side OIDC code flow with PKCE and the framework cookie scheme.
- Google, [OpenID Connect authentication URI parameters](https://developers.google.com/identity/openid-connect/openid-connect#authenticationuriparameters): documents `prompt=select_account` as prompting the user to select among currently signed-in Google accounts.
- Existing repository contract: `specs/003-hypothesis-api-tag-management/contracts/google-auth-and-hypothesis.md` requires server-side Google OIDC, stable `sub` identity, no Google tokens, and local sign-out.
