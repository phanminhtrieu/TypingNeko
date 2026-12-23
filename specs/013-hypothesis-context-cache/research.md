# Research: Hypothesis Context Cache

**Feature**: `013-hypothesis-context-cache`  
**Date**: 2026-12-22

## Current Architecture Findings

- `VocabularyContextService.ResolveAsync()` is the context read path used by the typing experience. It first validates the active session, learner, room, target, and successful typing attempt. It then resolves annotation context from the database. See [VocabularyContextService.cs](../../src/TypingNeko.Application/Services/VocabularyContextService.cs).
- Context is extracted from each annotation's original source webpage by `ISourcePageProvider`; the context lookup does not currently call the Hypothesis API. The Hypothesis API is used by room sync for annotation metadata. See [HypothesisSyncService.cs](../../src/TypingNeko.Application/Services/HypothesisSyncService.cs) and [SourcePageProvider.cs](../../src/TypingNeko.Infrastructure/Hypothesis/SourcePageProvider.cs).
- The database already persists the sentence, match range, status, and retrieval timestamp on `HypothesisAnnotation`. Context fields were introduced in the existing SQLite and PostgreSQL migration families. See [HypothesisAnnotation.cs](../../src/TypingNeko.Domain/Entities/HypothesisAnnotation.cs), [TypingNekoDbContext.cs](../../src/TypingNeko.Infrastructure/Persistence/TypingNekoDbContext.cs), and the existing [SQLite context-cache migration](../../src/TypingNeko.Infrastructure/Persistence/Migrations/20261219065759_AddAnnotationContextCache.cs) and [PostgreSQL context-cache migration](../../src/TypingNeko.Infrastructure.PostgresMigrations/Migrations/20261219065920_AddAnnotationContextCache.cs).
- The current success-cache TTL is seven days and the unavailable-result TTL is fifteen minutes. Successful room sync invalidates context when URI, highlighted text, or quote selectors change. These behaviors are in [AnnotationContextCachePolicy.cs](../../src/TypingNeko.Application/Services/AnnotationContextCachePolicy.cs) and [HypothesisSyncService.cs](../../src/TypingNeko.Application/Services/HypothesisSyncService.cs).
- The typing experience invokes the application service through its existing Blazor/JavaScript interop path; no separate public context HTTP endpoint is defined. See [TypingTest.razor](../../src/TypingNeko.App/Components/Pages/TypingTest.razor).
- Persistence uses EF Core 10 with both SQLite and PostgreSQL providers. Tests use xUnit and the application test project references the PostgreSQL migration assembly.

## Decisions

### Decision 1: Reuse the Existing Annotation Context Columns

**Decision**: Keep context on `HypothesisAnnotation`; do not introduce a separate cache entity or duplicate sentence records.

**Rationale**: The annotation row already has the stable source identity, learner and room scope, selector data, extracted sentence, match range, status, and timestamp. Reusing that record preserves the current multi-context aggregation behavior and avoids redundant storage.

**Alternatives considered**:
- A separate `SavedContext` table: rejected because the context is one-to-one with an annotation and source metadata already lives on the annotation. It would duplicate ownership/source identity and introduce synchronization consistency problems.
- Cache by normalized vocabulary text: rejected because a word can have multiple source annotations and distinct contexts, and same-text entries in different rooms or workspaces must remain isolated.

### Decision 2: Treat Available Context as Durable Until Source Metadata Changes

**Decision**: Successful (`Available`) context remains reusable from the database without a time-based expiry. When source extraction fails, a usable excerpt from the already-persisted quote selectors is a durable fallback and repeat reads do not retry the source page. If no usable excerpt exists, unavailable results retain the existing short retry interval. A successful room sync that changes an annotation's URI, highlighted text, or quote selectors invalidates that annotation's saved context; the next context request fetches and persists its new source sentence. An unchanged annotation does not cause a source-page fetch during sync.

**Rationale**: This provides a deterministic database-only repeat-read path and no longer silently turns an ordinary repeat read into an external lookup after seven days. It also limits invalidation to the existing sync change detector. This matches the explicit behavior in the clarification added to the feature spec.

**Alternatives considered**:
- Retain the seven-day success TTL: rejected because a repeated request after expiration would depend on an external source fetch, contradicting durable reuse.
- Retry every unavailable source result indefinitely: rejected when quote selectors already provide a usable excerpt, since repeated external calls do not improve the learner's immediate fallback; retain retries only when no excerpt can be shown.
- Refresh every annotation's source page during each room sync: rejected because the user asked for fast repeat reads, not extra network work on every sync; Hypothesis sync does not itself contain extracted source sentences.
- Cache indefinitely without any invalidation: rejected because it would keep using context for an annotation after its source URI or quote selectors changed in a successful sync.

### Decision 3: Preserve the Existing Workspace and Room Authorization Scope

**Decision**: Keep context reads scoped through the authenticated learner, active practice session, selected room, and annotation identity as already enforced in the application service.

**Rationale**: The current authenticated workspace and session checks provide the correct isolation boundary. Context must never be selected by vocabulary text or browser-supplied learner identity alone.

**Alternatives considered**:
- Return a cache entry based only on vocabulary text: rejected because identical text can belong to distinct learners, rooms, and annotations.

### Decision 4: Keep Source Fetches Bounded and Non-Blocking for Practice

**Decision**: On a cache miss or invalidated entry, continue using the existing source URI validation, bounded source-page provider, timeout, sentence extraction, selector excerpt fallback, and recoverable unavailable result. A cache-hit read does not require the Hypothesis connection or any source-page network request.

**Rationale**: The existing source-page safeguards and fallback behavior are appropriate and already protect the typing flow from remote source errors.

**Alternatives considered**:
- Fetch source pages directly inside the UI: rejected because that would bypass central persistence, authorization, safety, and timeout rules.
- Fail typing practice when remote source extraction fails: rejected because existing behavior and requirements treat context as optional.

### Decision 5: No New Database Schema Migration

**Decision**: Change cache policy and add coverage without a new table or columns. Verify current EF model snapshots and migration tests remain consistent.

**Rationale**: All required values are already stored in the database on `HypothesisAnnotation`, and the feature changes cache lifetime/refresh behavior rather than the stored shape.

**Alternatives considered**:
- Add another migration solely for a new cache entity: rejected as duplicate persistence with no required new data.

### Decision 6: No New External Contract

**Decision**: Preserve the existing internal Blazor/JS interop result contract; do not add a `contracts/` artifact for a public API that this feature does not introduce.

**Rationale**: The current UI calls `VocabularyContextService` through the page's JS-invokable handler. This feature changes cache behavior and does not add a network endpoint or public interface.

### Decision 7: Complete Saved-Context Preload Before Enabling Typing

**Decision**: For a practice session, load reusable full contexts and selector-derived excerpt fallbacks from the database before enabling typing input. Keep any source-page fetch limited to the context requested after a cache miss; context for saved misses remains recoverable through the existing reveal flow.

**Rationale**: Background preloading can race with a fast typist: a word may be completed before the context arrives, leaving the server call latency visible. A readiness gate guarantees that saved context is already on the client when input starts, so revealing it is synchronous and immediate. The cost is a short, explicit wait before typing begins.

**Implementation constraint**: The preload endpoint must return only reusable saved results and must not wait on source-page fetches for cold entries. It must validate the active session, learner, room, and requested vocabulary IDs before returning results. If preload fails or yields no saved contexts, the UI must still become ready and use the existing post-completion resolve flow for misses.

**Alternatives considered**:
- Keep preload in the background: rejected because it cannot guarantee immediate display when the learner reaches a completed word before preload finishes.
- Store a second copy in browser storage: rejected because server database preloading suffices and avoids extra client-side persistence and invalidation concerns.
- Preload by fetching source pages for all uncached items: rejected because that would delay session startup with many external requests and exceed the requirement to preload reusable saved context only.

## Risks and Constraints

- A source page can change while its Hypothesis annotation URI and selectors remain identical. Under the selected no-expiry policy, such a page change is not discovered by a repeat read or ordinary sync; a deliberate future refresh mechanism would need a separate requirement.
- The annotation table uses the Hypothesis annotation ID as its primary key. Existing code assumes that ID uniquely identifies an annotation globally; the feature retains the existing assumption.
- Available sentences are bounded to 2,000 characters, and match offsets must remain valid for the stored sentence. Existing validation must remain in force.
- If a changed annotation's new source cannot be retrieved, show the existing recoverable unavailable/selector-excerpt behavior; never manufacture a sentence or a match range.
