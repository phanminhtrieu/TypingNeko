# Research: Hypothesis Vocabulary Typing Practice

## Decision: Use Blazor Server on .NET 10

**Rationale**: The workspace has .NET SDK 10.0.300 available, and Blazor Server provides interactive UI while keeping Hypothesis credentials and private vocabulary data on the server.

**Alternatives considered**:
- Blazor WebAssembly: simpler static hosting, but exposes API calls and credential handling complexity to the browser.
- ASP.NET MVC with JavaScript: viable, but less aligned with a component-based typing UI.

## Decision: Integrate with Hypothesis API v1 server-side

**Rationale**: The official API exposes a search endpoint and annotation models. Server-side HTTP calls allow the Hypothesis token to remain secret and add retries, normalization, and deduplication without browser trust boundaries.

**Alternatives considered**:
- Browser calls with an injected token: rejected because credentials would be exposed to JavaScript.
- Direct browser extension communication: rejected because no Hypothesis extension API contract was requested and this would couple the web app to Chrome.

## Decision: Use explicit synchronization with server caching

**Rationale**: The specification does not require real-time updates. A sync action and refresh-on-open behavior match the user flow while preserving the last successful import during temporary API failures.

**Alternatives considered**:
- Real-time WebSocket synchronization: unnecessary complexity for the MVP.
- Always-live API queries: could make typing and vocabulary management unavailable during temporary outages.

## Decision: Import exact highlighted text

**Rationale**: Hypothesis annotations identify highlighted text through target selectors. The `exact` selector is preferred because it represents the user's highlighted selection, while annotation text is comment/note content and may not be the highlight.

**Alternatives considered**:
- Importing annotation text: rejected because note/comment content is not guaranteed to contain the highlight.
- Using only one annotation field: rejected because annotations can vary in shape and fallback support is necessary.

## Decision: Use EF Core with SQLite for MVP persistence

**Rationale**: SQLite has low setup cost, works with EF Core, and is suitable for a single-learner local or small-server MVP. The data model is provider-independent enough to move to another EF Core database later.

**Alternatives considered**:
- In-memory storage: rejected because practice history must survive browser or server sessions.
- SQL Server/PostgreSQL at the start: viable but adds deployment and infrastructure complexity before MVP validation.

## Decision: Single application user for MVP

**Rationale**: The requested experience is personal typing practice. The MVP can provide a local profile and secure token configuration instead of implementing a separate application account system prematurely.

**Alternatives considered**:
- External identity provider: excluded until multi-user or hosted deployment is required.
- No persistent learner identity: insufficient because practice history and settings must persist.

## Decision: Character comparison rules

**Rationale**: Display text retains meaningful punctuation and capitalization. The normalized comparison key uses Unicode-friendly whitespace and case folding only for deduplication, while exact submission compares the learner's visible response to the displayed entry.

**Alternatives considered**:
- Ignore punctuation/case during typing: rejected because it reduces typing fidelity.
- Full regex or language-aware matching: unnecessary for the MVP.
