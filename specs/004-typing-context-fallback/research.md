# Research: Typing Context Fallback

## Decision 1: Obtain a sentence from the original source without unrestricted URL fetching

- **Decision**: Resolve context on demand through an isolated source-page retrieval service. Treat every annotation URI as untrusted. Allow only absolute HTTP on port 80 or HTTPS on port 443, reject user-info, deny non-public destinations at connection time, disable implicit redirects, and revalidate at most 3 redirects. Send no cookies or Hypothesis credentials, request identity encoding and reject encoded responses, cap response headers at 16 KiB and body at 2 MiB, use a 5-second per-source timeout and a 15-second per-resolution deadline, and cap concurrency at 8 fetches application-wide / 4 per resolution. Parse bounded HTML without executing scripts or loading subresources. Retrieval failures or work remaining at the aggregate deadline produce unavailable context and never fail vocabulary sync or practice.
- **Rationale**: The user clarified that context comes from the original source page. Hypothesis quote selectors do not guarantee sentence-length context. A generic server `HttpClient.GetAsync(annotationUri)` would create SSRF exposure; extracting the sentence from the page is needed to satisfy the requested behavior.
- **Alternatives considered**:
  - Use only Hypothesis `prefix` and `suffix`: safer/easier but they may be short (the Hypothesis client currently captures approximately 32 characters) and do not reliably provide a sentence.
  - Fetch arbitrary URLs using the app's normal HTTP client: rejected because validation can be bypassed by redirects, DNS rebinding, private/link-local addresses, or oversized/slow responses.
  - Browser content-script capture: avoids server-side fetching but would require a browser extension or source-page permission flow that does not exist in this app; cross-origin page access is not available from the current app for many sources.

## Decision 2: Use quote selectors to locate the highlight and derive a sentence

- **Decision**: Deserialize the Hypothesis `TextQuoteSelector` fields `exact` (required) and optional `prefix` and `suffix`. Parse visible text from the source HTML into a bounded normalized text representation. Locate `exact`; use prefix/suffix to disambiguate multiple occurrences. Return a context only when the quote can be located unambiguously, along with its match offset and length in the sentence. Do not treat Hypothesis annotation comment text as page context.
- **Rationale**: The W3C Web Annotation model defines `exact` as the quote and allows optional prefix/suffix anchors. Prefix and suffix are clues for location, not a complete sentence or reliable sentence boundary. Retaining the match offset allows precise highlighting even if the word appears more than once in the sentence.
- **Alternatives considered**:
  - Highlight the first case-insensitive occurrence in extracted text: rejected because repeated words or changed pages can highlight the wrong occurrence.
  - Guess a sentence if multiple matches remain: rejected; missing/ambiguous context should use the documented unavailable state.

## Decision 3: Extract plain text with a non-executing HTML parser

- **Decision**: Use AngleSharp core (or an already-present equivalent, if discovered at implementation) to parse HTML. Exclude script, style, template, and other non-content elements; normalize whitespace; apply explicit document and output limits; return at most the sentence containing the matched quote. Do not enable a browser, JavaScript, or network requester.
- **Rationale**: A standards-oriented DOM parser is more reliable than regex for HTML boundaries and permits safe text-only extraction without rendering active page content.
- **Alternatives considered**:
  - Regex-based HTML stripping: rejected because nested markup, entities, malformed markup, and script/style content make it unreliable.
  - Full headless browser: rejected as unnecessary, resource-heavy, and expands the network and script execution surface.

## Decision 4: Cache context per source annotation and resolve only when needed

- **Decision**: Store an optional context status, bounded sentence, match offset/length, and fetch timestamp with each existing `HypothesisAnnotation`. On the first context reveal for a practice item, resolve annotations associated with that item in the active learner/room scope; reuse a valid cached result and request each unique source URI at most once per resolution. Cache unavailable outcomes briefly (15 minutes) to avoid repeated failures; cache successful context until the annotation source/quote changes or the cache reaches a 7-day refresh age. Cache failures are non-fatal.
- **Rationale**: Each word may have multiple annotation/source occurrences, and context must survive session changes while avoiding repeat external requests. Per-annotation caching maps directly to current annotation IDs and avoids a new relationship table. Short negative caching allows temporary failures to recover.
- **Alternatives considered**:
  - Fetch source pages at every room sync: rejected because it couples external website availability/latency to sync and risks exceeding existing room-sync expectations.
  - Fetch on every reveal: rejected because it repeats network work and makes practice latency unpredictable.
  - Cache only in memory: rejected because restarts lose context and repeat requests.

## Decision 5: Keep context display outside typing correctness and use a shared key state machine

- **Decision**: Preserve the existing correct-character and complete-word feedback. Model the UI as typing, correct/awaiting-reveal, loading-context, context-visible, and next-item/session-complete states. Space and Enter share the reveal/advance transitions; spaces required by phrases remain typing input. Ignore repeat/extra advance input while context is loading. Keep source opening and reveal separate from attempt accuracy and completion. Session elapsed duration continues to measure active wall-clock session time through context review and progression.
- **Rationale**: The spec requires the completed word to remain visible, two explicit post-completion actions, phrase-space handling, and stable practice results. The current JS submits and advances immediately on Space or Enter, so the state must become explicit. The existing session duration is wall-clock based; retaining it avoids silently changing measurement semantics.
- **Alternatives considered**:
  - Advance immediately on Enter: rejected by the user's clarification that Enter mirrors Space.
  - Make context opening complete/score another attempt: rejected because context is not a typing attempt.

## Decision 6: Migrate both supported relational providers

- **Decision**: Add annotation-context cache columns to the shared EF Core model, generate/test SQLite and PostgreSQL migrations in their existing projects, and preserve existing annotations with null context fields.
- **Rationale**: The app uses SQLite locally and PostgreSQL for deployed instances; both providers run migrations at startup and must remain schema-compatible.
- **Alternatives considered**:
  - Store all contexts in an in-memory cache: rejected because context would be lost between sessions and deployments.
  - Add a new database/project: rejected because the existing annotation entity and provider migrations are the smallest fit.

## Decision 7: Make sentence deduplication and the extraction success metric deterministic

- **Decision**: Deduplicate fallback sentences per vocabulary item using Unicode Form C, outer whitespace trimming, internal whitespace-run collapse to one ASCII space, and invariant case-insensitive comparison; punctuation remains significant and the first sentence's display form is preserved. Sort candidates by canonical source URI (lowercase scheme/host and normalized default port, remaining components ordinal) then annotation ID ordinal; retain the first safe source for duplicates. Verify extraction against 20 fixed valid HTML fixtures with uniquely locatable quotes and expected sentence/match ranges; at least 19/20 must succeed. Ambiguous/unavailable cases have separate negative fixtures and are excluded from this valid-fixture denominator.
- **Rationale**: The spec requires duplicate suppression and a measurable extraction-success target. Explicit canonicalization and a fixed fixture denominator make results reproducible and prevent different implementations from choosing different source links.
- **Alternatives considered**:
  - Deduplicate raw sentence strings: rejected because equivalent whitespace and Unicode forms produce duplicate cards.
  - Include ambiguous/unavailable pages in the success denominator: rejected because those inputs are required to produce no card, not a successful extraction.

## Evidence and sources

- Hypothesis API annotation selector shape: [Hypothesis API reference](https://h.readthedocs.io/en/latest/api-reference/) and Hypothesis client [`TextQuoteSelector` / `Target` types](https://github.com/hypothesis/client/blob/main/src/types/api.ts).
- Quote selector semantics and optional prefix/suffix: [W3C Web Annotation Data Model, Text Quote Selector](https://www.w3.org/TR/annotation-model/#text-quote-selector).
- SSRF defenses and URL/DNS/redirect risks: [OWASP SSRF Prevention Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/Server_Side_Request_Forgery_Prevention_Cheat_Sheet.html).
- Redirect behavior: [.NET `HttpClientHandler.AllowAutoRedirect`](https://learn.microsoft.com/en-us/dotnet/api/system.net.http.httpclienthandler.allowautoredirect).
- Response streaming and timeout boundary: [.NET `HttpCompletionOption`](https://learn.microsoft.com/en-us/dotnet/api/system.net.http.httpcompletionoption).
- Connection-time IP enforcement option: [.NET `SocketsHttpHandler.ConnectCallback`](https://learn.microsoft.com/en-us/dotnet/api/system.net.http.socketshttphandler.connectcallback).
- DOM parsing option: [AngleSharp documentation](https://anglesharp.github.io/docs/anglesharp/).
- Repository evidence: `TypingTest.razor.js` currently submits/advances on Space and Enter; `VocabularyDto` currently carries only one source URI/annotation ID; `HypothesisSyncService` stores annotation URI/highlight but no source text; SQLite and PostgreSQL migrations are separate.
