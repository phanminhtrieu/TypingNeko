# Quickstart: Validate Typing Context Fallback

## Prerequisites

- .NET 10 SDK and the repository's restored packages.
- A local development database (SQLite is the default); PostgreSQL configuration is optional for the provider-specific migration check.
- A signed-in TypingNeko learner with a connected Hypothesis account, a joined room, and imported vocabulary annotations pointing to reachable public HTTPS pages. At least one test annotation should have a unique phrase on the page; another should have an unavailable or ambiguous source.

## Automated validation

From the repository root:

```powershell
dotnet restore TypingNeko.slnx
dotnet test TypingNeko.slnx
```

The implementation tests should cover:

- Space and Enter reveal/advance transitions, both mixed-key combinations, key repeat while loading, phrase-internal spaces, and final-item completion.
- Multiple contexts, stable deduplication and ordering, highlighted match offsets, unavailable context, and unchanged practice attempt counts/accuracy.
- Quote matching with exact/prefix/suffix, repeated/ambiguous quote behavior, changed source content, and sentence/output bounds.
- Rejection of non-HTTP(S), user-info, disallowed ports, loopback/private/link-local/reserved IPv4 and IPv6 destinations, redirect-to-private targets, oversized/slow responses, non-HTML responses, and malformed content, using controlled DNS/HTTP fakes rather than live private-network requests.
- Safe rendering/navigation behavior and cross-learner/room isolation.
- SQLite and PostgreSQL model/migration compatibility, including upgrades with existing annotations that have no cached context.

### Fixed extraction-correctness corpus

Use exactly 20 checked-in or inline deterministic HTML fixtures, each with a unique, uniquely locatable quote and expected sentence/match range. Include plain text, nested inline markup, HTML entities, whitespace/newline normalization, optional prefix/suffix, repeated quote resolved by selector context, sentence punctuation, Unicode text, and quote-at-sentence-boundary cases. At least 19 of the 20 fixtures must return the expected sentence and exact match range; the denominator is all 20 valid fixtures. Keep separate negative fixtures for ambiguous quotes, missing quotes, unsupported content, and inaccessible sources; these must return unavailable and are not part of the 20-fixture success ratio.

Use explicit retrieval-policy expectations in controlled tests: HTTP only on port 80, HTTPS only on port 443, at most 3 redirects with every hop revalidated, maximum 5 seconds per source, maximum 15 seconds per resolution, 16 KiB response headers, 2 MiB response body, at most 8 active fetches application-wide and 4 per resolution, and identity encoding only. Verify cache policy separately: available results are fresh for 7 days; unavailable results are cached for 15 minutes; changed URI or quote selector invalidates either outcome immediately.

## Manual end-to-end scenario

1. Run the app locally with SQLite using the configuration in [README.md](../../README.md).
2. Sign in, connect Hypothesis, and sync one joined room containing a tagged highlight on a stable public source page.
3. Open that room's practice flow and type the displayed vocabulary word exactly.
4. Verify the completed word remains green. Press Space once; verify the attempt is submitted immediately, the under-word prompt becomes a visible spinner while context is loading (or immediately becomes context), then a sentence card appears with the exact occurrence highlighted. Confirm the item has not advanced.
5. On a separate item, use Enter to reveal and Space to advance. On another, use Space to reveal and Enter to advance.
6. Click a context card and verify the corresponding source opens independently; return to the still-visible practice item and advance.
7. Repeat with multiple annotations for the same normalized vocabulary entry and verify distinct sentences appear as separate cards while duplicates collapse.
8. Repeat with an unavailable/ambiguous source and verify the unavailable message appears and the next Space or Enter continues practice.
9. Confirm existing session results remain consistent: each successful typed item is counted once; context reveal and source opening do not change attempt accuracy or completion state.

Expected behavior and data shape are specified in [typing-context-ui.md](contracts/typing-context-ui.md) and [data-model.md](data-model.md).
