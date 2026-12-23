# Research: Daily Practice Tag Filter

## Decision 1: Keep Daily Practice as a direct Blazor-to-application-service flow

- **Decision**: Extend the existing Daily Practice page, application contracts, and `DailyPracticeService`; do not introduce a new HTTP API.
- **Rationale**: The app's `/daily` experience injects application services directly. Existing vocabulary tag CRUD endpoints are separate and do not define a Daily Practice API contract.
- **Alternatives considered**: Add HTTP endpoints for tag selection and schedule/practice operations. Rejected because it duplicates the current internal UI-service path without another consumer requirement.

## Decision 2: Treat the selected set as an explicit runtime filter, separate from configured sync tags

- **Decision**: The chooser reads the learner's configured tags; selecting a subset affects Daily Practice eligibility only. Hypothesis room sync continues using all configured tags. Multiple selected tags use OR matching: an annotation is eligible when any annotation tag matches the selection.
- **Rationale**: Sync tags represent the configured vocabulary source. Applying the temporary subset to sync could remove content needed by other daily selections or alter room availability. Current daily eligibility already uses OR matching.
- **Alternatives considered**: Synchronize only the selected subset, or require an annotation to match every selected tag. Rejected because those options change existing synchronization or tag-filter semantics.

## Decision 3: Preserve selection across navigation and validate against the learner's configuration

- **Decision**: Carry selected tag values through daily schedule URLs and the typing page's daily-return URL, canonicalize them for service use, and validate every value against the signed-in learner's current configured tags. Keep the chooser's initial default as all configured tags; do not persist a last-used selection preference.
- **Rationale**: The schedule and typing flows are addressable through query parameters today; carrying selection in that flow preserves week/date browsing, refresh, and return navigation. Validation prevents a caller from filtering with unconfigured tag names or crossing learner boundaries.
- **Alternatives considered**: Use browser-only transient memory, which loses selection across refresh/navigation; add a separate persisted tag-selection entity, which introduces more lifecycle and cleanup state than the existing flow requires. Query parameters are accepted as UI navigation state, not trusted service input.

## Decision 4: Make the selected tag set part of daily assignment identity and snapshot it

- **Decision**: Store a canonical selected-tag snapshot and stable selection fingerprint on each daily assignment. Scope assignment uniqueness and schedule lookup by learner, room, date, and selection fingerprint. Use a deterministic normalization/order so the same set in a different chooser order resolves to the same assignment. Progress remains attached to assignment-linked sessions and targets.
- **Rationale**: The current assignment key is learner + room + date; separate selections otherwise collide and would share section words/completion. Assignment-linked sessions already provide the correct isolation boundary once assignment identity is distinct.
- **Alternatives considered**: Filter only a started session, which cannot consistently evaluate sections in the schedule or resume filtered progress; replace the existing assignment when selection changes, which destroys isolation and contradicts the accepted clarification.

## Decision 5: Preserve pre-feature assignments as the legacy all-tags section

- **Decision**: The schema migration adds a legacy selection identity to existing assignments, relaxes the old uniqueness key to include selection identity, and keeps existing assignment words and linked sessions intact. When the current default all-configured selection is requested, service lookup may reuse the legacy assignment; any other set receives a distinct assignment.
- **Rationale**: Existing rows did not record which configured tag list produced their snapshot. Treating them as the established all-tags behavior preserves history without fabricating a historical selection; future assignments can store exact selected tags.
- **Alternatives considered**: Delete/rebuild assignments (loses immutable snapshots and risks progress), or infer historical filters from today's configuration (incorrect when settings changed). Rejected.

## Decision 6: Apply the same selection to every date and all practice entry points

- **Decision**: Add selected-tag input to schedule availability/counting, section creation/reconciliation, start, and restart-by-assignment paths. Carry it through room-choice routing, daily URL updates, and typing return navigation. Empty configured-tag workspaces bypass the chooser and retain current behavior.
- **Rationale**: Filtering only the initial start action would cause schedule availability and subsequent dates to disagree. The no-configured-tags branch is explicitly required to preserve today's existing behavior.
- **Alternatives considered**: Apply filtering only on today's immediate-start path; rejected because it breaks the no-section-today schedule path and week browsing.

## Existing project constraints

- The solution is a .NET solution split into App, Application, Domain, Infrastructure, and PostgreSQL migration projects.
- The UI lives in Blazor components; Daily Practice calls application services directly.
- Daily practice data and vocabulary-tag settings are persisted in the existing EF Core context. SQLite and PostgreSQL have separate migration tracks that must remain in sync.
- `VocabularyTagService.GetTagsAsync` seeds `vocab` when configuration is uninitialized but returns an explicit empty tag list as empty. Keep this distinction when deciding whether to show the chooser.
- `DailyPracticeService` currently has legacy fallback behavior for daily eligibility; selected-tag implementation must preserve existing no-tag/legacy behavior rather than unintentionally broadening eligibility.
- The Spec Kit constitution file contains template placeholders rather than ratified principles; use established project layering and test projects as the applicable quality constraints.
