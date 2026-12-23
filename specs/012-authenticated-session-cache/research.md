# Research: Authenticated Session Metadata Cache

## Decision 1: Put only a compact per-room active-count snapshot in the protected auth ticket

- **Decision**: Store a versioned, compact map of `groupId → active vocabulary count` in the existing authenticated cookie ticket. Keep identity/workspace claims and authentication as the only authority for access. Do not put room names, room lists, tags, or individual vocabulary data in the map.
- **Rationale**: The user explicitly requested cookie/session caching, and a count map is substantially smaller than the source vocabulary. The existing cookie already uses ASP.NET Core cookie authentication with persistent 30-day expiration and Data Protection. A ticket-protected claim is integrity-protected and encrypted by the configured cookie ticket format; client-provided edits are not trusted.
- **Alternatives considered**:
  - Keep querying counts from the database every time rooms are loaded: simplest, but fails the requested reduction in repeated count reads.
  - Store all room/vocabulary metadata in the cookie: rejected because the lists can grow, become stale, and increase every request's Cookie header size.
  - Use a server-side distributed cache keyed by an opaque session identifier: safer for a large map and avoids large request cookies, but adds infrastructure and does not satisfy the requested cookie-carried data as directly.

## Decision 2: Initialize cookie data before issuing the ticket; do not rely on claims transformation persistence

- **Decision**: Enrich the principal in the authentication completion path before the cookie is issued. Do this for both Google OIDC and Development sign-in. Keep `IClaimsTransformation` only for request-time compatibility/fallback if needed; it must not be relied on to persist new claims into the cookie.
- **Rationale**: The existing workspace claim transformation runs while a principal is authenticated, whereas the OIDC handler creates the cookie ticket as part of the sign-in callback. Claims added after cookie issuance are not necessarily persisted for the next request. The Development login path separately creates a principal and calls `SignInAsync`, so both paths must share metadata enrichment.
- **Alternatives considered**:
  - Add count claims in `IClaimsTransformation`: rejected as a persistence mechanism because transformation is request-time and can repeat work.
  - Add one claim per room: rejected in favor of one bounded, versioned compact map, reducing claim overhead.

## Decision 3: Refresh counts only after committed mutations and reissue the ticket through browser HTTP responses

- **Decision**: After a Sync saves successfully (both `success` and `empty`) or a vocabulary activation/deactivation saves successfully, recompute authoritative active counts and refresh the count map on the authenticated principal, then issue the updated cookie on that HTTP response. Do not refresh after failed Sync. Keep cookie expiration and persistence unchanged. Have interactive-server UI actions invoke their authenticated endpoints through same-origin browser `fetch` (with the HttpOnly cookie sent automatically), not a server-side `HttpClient` that lacks the browser's cookie. Return the updated room count so the active circuit can refresh its in-memory room summary; the ticket is the durable source for subsequent requests/circuits.
- **Rationale**: `HypothesisSyncService.SyncRoomAsync` may add, reactivate, or deactivate active entries; `empty` is a committed successful sync that can deactivate entries. `VocabularyService.UpdateAsync` changes `IsActive` and persists the change. The dashboard currently calls services directly from a circuit, and the vocabulary remove action also calls its service directly. A circuit event cannot reliably set a browser `Set-Cookie`; a same-origin browser HTTP response can, while returning the count lets the current UI update without forcing a full-page reload.
- **Alternatives considered**:
  - Refresh only the room currently shown in UI memory: rejected because subsequent requests/circuits need the count in the cookie.
  - Reissue cookie from a Blazor event handler or server-side HTTP client: rejected because there may be no mutable browser response or the user's browser cookie on that request.
  - Refresh on every room read: rejected because it retains repeated count reads and does not reduce lookup work.

## Decision 4: Bound total protected-cookie size and fail over to authoritative reads

- **Decision**: Encode counts as a single compact versioned claim. Measure the protected ticket/cookie value against a conservative total-cookie budget chosen for the deployed ingress/proxy request-header limits. If the count map would exceed the budget, omit the map (do not truncate it) and use the authenticated authoritative count lookup for missing cache data. Sign-in must still succeed. Track/verify cookie size in automated tests.
- **Rationale**: Browser cookie limits are not the only constraint: all cookies are sent with requests and reverse proxies also impose header limits. ASP.NET Core cookie chunking does not remove total request-header limits. Because room count is not specified as a hard upper bound, a safe fallback is necessary.
- **Alternatives considered**:
  - Rely on automatic chunking: rejected as it can still exceed request/proxy header limits.
  - Truncate entries to fit: rejected because it produces incomplete room data without a reliable indication.
  - Block sign-in if oversized: rejected because performance caching must not break authentication.

## Decision 5: Keep counts authoritative and isolated

- **Decision**: Count active entries using both authenticated learner/workspace and room/group scope. Read a cached count only for the matching authenticated workspace and requested room. Missing, invalid-version, or malformed cache data falls back to the authoritative database. Never use counts to authorize access.
- **Rationale**: Existing room DTO counts are computed from active vocabulary entries scoped by learner and group. The same semantics are used for cache refresh. This prevents cross-room or cross-account leakage and provides deterministic recovery.
- **Alternatives considered**:
  - Cache only a global count: rejected because counts need to remain separate per room.
  - Treat count claims as access or ownership proof: rejected; the existing authenticated identity/workspace remains authoritative.

## Verified codebase facts and performance implications

- The application targets .NET 10 and uses ASP.NET Core cookie authentication, Razor Components with Interactive Server, EF Core, and PostgreSQL. App-level tests use xUnit and `Microsoft.AspNetCore.Mvc.Testing`.
- `TypingNeko.Auth` is HttpOnly, SameSite=Lax, Secure outside Development, persistent for 30 days, and non-sliding. Google OIDC does not save provider tokens.
- Active room counts are projected in `HypothesisSyncService.GetRoomDtosAsync` from `VocabularyEntries` where learner, group, and `IsActive` match. The existing room list refresh can also call Hypothesis to check membership; a cached count alone does not remove that remote membership refresh or the room-list retrieval. The measured target is therefore eliminating repeated count queries/metadata lookup for pages with a valid cached count, not claiming all room-list or Hypothesis round trips disappear.
- Room counts are shown on Home, Daily Practice, Vocabulary, and Typing Test pages. The Dashboard and Vocabulary mutations currently call application services directly from Blazor circuit events. These mutations need authenticated HTTP response paths to refresh the cookie.
- `DailyPracticeService` has a separate active vocabulary count used by a legacy fallback for practice scheduling. That operation has distinct semantics and stays authoritative; it is not replaced by the display-count cache.

## Validation implications

- Decode the protected cookie in app tests and assert the map is compact, versioned, active-only, room-keyed, and account-isolated.
- Verify initial cookie issuance loads authoritative counts for the authenticated workspace and Development sign-in has the same behavior.
- Verify successful and empty Sync refresh the changed room's count, failed Sync does not refresh from uncommitted changes, and activation/deactivation refreshes only after persistence succeeds.
- Verify stale/malformed/missing cache entries fall back to an authenticated learner-and-room-scoped query and never authorize requests.
- Verify sign-out, expiry, account switch, and oversized map behavior; preserve existing 30-day cookie semantics.
- Compare count-query/metadata lookup counts on repeated room-summary navigation. Record cookie bytes and ensure the request remains within the configured budget.
