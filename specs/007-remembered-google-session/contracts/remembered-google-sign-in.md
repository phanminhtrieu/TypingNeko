# Remembered Google Sign-In Contract

## Authentication entry

- Google remains the only production sign-in provider, using the existing server-side OIDC authorization-code flow with PKCE and validated issuer, audience, signature, nonce, state, and stable `sub`.
- A successful Google sign-in creates the existing TypingNeko application authentication cookie as a persistent browser cookie.
- The ticket has a fixed absolute lifetime of 30 days from sign-in. Ordinary inactivity does not shorten that lifetime, and activity does not extend it.
- The cookie remains HTTP-only, `SameSite=Lax`, and secure in production. The application stores no Google access or refresh tokens and does not rely on browser profile storage for authentication.
- After local sign-out, a subsequent Google challenge presents the Google account chooser to support account switching.

## Protected routes and identity

- Protected application pages and data endpoints continue to require an authenticated principal with the workspace claim.
- The Google `sub` remains the stable workspace identity. Email and display name are attributes, not authorization keys.
- Missing, expired, malformed, undecryptable, or otherwise invalid application cookies do not authorize any protected response. The user must use the existing sign-in flow again.
- No new authentication or user-data endpoint is introduced.

## Sign-out

- `POST /auth/logout` remains a local TypingNeko sign-out and clears the application authentication cookie.
- After sign-out, protected requests from that browser cookie must fail authentication; the next sign-in flow allows selecting a Google account.
- Local sign-out does not sign the user out of Google globally, revoke Google credentials, delete the workspace, or clear Hypothesis/practice data.

## Revocation boundary

- TypingNeko can enforce local sign-out and the 30-day absolute expiry.
- Because this feature does not retain Google tokens or introduce online provider checks, Google-side account revocation/disablement is not observed during an already-issued TypingNeko ticket. It is encountered on a subsequent Google authentication attempt.

## Compatibility and operational requirements

- The cookie name and existing protected-route/workspace authorization behavior remain compatible.
- Data Protection keys must be durable and consistent across application restarts/instances. If the cookie cannot be decrypted, authentication fails closed and the learner signs in again.
- Development's local test identity must use the same persistent-ticket lifetime behavior so development and production flows can be validated consistently; it remains development-only.
