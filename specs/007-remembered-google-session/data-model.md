# Data Model: Remembered Google Sign-In

This feature adds no persistent domain or database entities. Authentication state remains a protected ASP.NET Core cookie ticket issued from the validated Google identity.

## Authentication Ticket

Represents the currently authenticated TypingNeko identity carried in the application cookie.

| Field / property | Meaning | Validation / lifecycle |
|---|---|---|
| Google subject (`sub`) | Stable identifier linking the authenticated Google identity to one TypingNeko workspace | Required and validated by the existing OIDC callback; never substitute email for this identifier |
| Workspace identifier | Workspace authorized for this identity | Derived/validated by the existing claims transformation and fallback authorization policy |
| Issued time | Time the successful authentication ticket is created | Set by the authentication system |
| Expiration time | Fixed absolute end of the remembered sign-in | 30 days after successful sign-in; not extended by activity |
| Persistent-cookie marker | Allows the browser cookie to survive browser restart | Set only on successful sign-in; cookie remains HTTP-only and secure in production |

### Lifecycle

1. Google validates the user through the existing OIDC authorization-code flow.
2. TypingNeko validates the `sub`, resolves the corresponding workspace, and issues a persistent application cookie with the fixed ticket expiration.
3. Authenticated requests use the protected cookie ticket and workspace authorization claims; profile data in browser storage is never an authentication source.
4. Local sign-out deletes the application cookie. Expiration, invalid protection data, or missing/invalid identity denies protected access and leads to Google sign-in.
5. A new successful Google sign-in creates a new 30-day ticket. Google-side revocation is not checked during an existing local ticket's lifetime.

## Existing entities (unchanged)

- **Google Identity**: represented by the validated OIDC `sub` and current identity claims.
- **User Workspace**: existing learner/workspace record mapped to the `sub`; workspace ownership and data isolation are unchanged.

## Data handling constraints

- Do not persist Google access or refresh tokens for this feature.
- Do not put authentication authority, tokens, or profile data in JavaScript-readable `localStorage` or `sessionStorage`.
- Keep the cookie protected by ASP.NET Core Data Protection. Key-ring durability and consistency across deployment restarts/instances are required to preserve valid tickets.
- No database migration or new domain table is required under the fixed-expiration, local-sign-out policy.
