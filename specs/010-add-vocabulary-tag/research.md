# Phase 0 Research: Add Vocabulary Tag

## Decision 1: Bind the add-tag field on input

**Decision**: Use Blazor's `@bind:event="oninput"` for the add-tag field so `newTag` is updated while the learner types.

**Rationale**: The existing `@bind` uses the default change event. In a browser, a change can occur on blur or a related form action rather than immediately during text entry. This can leave the component value stale when Enter submits directly from the focused field.

**Alternatives considered**:
- Keep the default binding and add a blur handler: fixes the timing sometimes but introduces pointer/focus dependencies and may still lose Enter timing.
- Read the DOM value imperatively: unnecessary, fragile, and inconsistent with Blazor state handling.

## Decision 2: Guard the add operation with busy state

**Decision**: Set a shared or tag-specific busy state before beginning the tag mutation and clear it after success or failure. Reject add calls while an operation is pending.

**Rationale**: The existing add method is async and the UI can receive repeated Enter or button activations before the database mutation completes. A guard prevents duplicate requests and gives disabled controls clear feedback.

**Alternatives considered**:
- Depend only on the service duplicate check: this prevents the same name from being persisted twice but may allow duplicate service calls and does not reliably stop repeated UI activation.
- Debounce submit events: unnecessary; submit should remain immediate, with an explicit in-progress guard being more deterministic.

## Decision 3: Preserve existing service validation and persistence

**Decision**: Keep validation, trimming, case-insensitive uniqueness, and persistence in `VocabularyTagService`; do not duplicate validation as the sole mechanism.

**Rationale**: Existing application tests and API endpoints already establish these rules. The UI should surface service errors while the service remains the authority for all callers.

**Alternatives considered**:
- Move validation entirely into the component: weaker because API callers could bypass UI checks.
- Change the stored data model or add a new service: not needed for this interaction bug.

## Existing unknowns resolved

- **No clarification needed**: The feature is limited to the existing Settings add-tag form.
- **No schema change**: Existing learner JSON configuration remains valid.
- **No API contract change**: The existing POST endpoint and `UpdateVocabularyTagRequest` remain sufficient.
