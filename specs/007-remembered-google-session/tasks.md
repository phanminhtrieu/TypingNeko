# Tasks: Remembered Google Sign-In

**Input**: Design documents from `specs/007-remembered-google-session/`

**Prerequisites**: `plan.md`, `spec.md`, `research.md`, `data-model.md`, `contracts/remembered-google-sign-in.md`, `quickstart.md`

**Tests**: Included because the specification defines acceptance scenarios and requires behavior at sign-in, expiration, sign-out, and account switching to be verified.

**Organization**: Tasks are grouped by user story so each increment can be implemented and checked independently.

## Phase 1: Setup

**Purpose**: The repository, .NET projects, and authentication infrastructure already exist. No project initialization or new dependency is required.

_No setup tasks._

---

## Phase 2: Foundational

**Purpose**: Prepare authentication integration tests to verify real cookie behavior for both stories.

- [X] T001 Extend the app test host to issue and replay the real `TypingNeko.Auth` cookie and inspect cookie-authentication settings, while retaining test Google identities, in `tests/TypingNeko.App.Tests/TestWebApplicationFactory.cs`

**Checkpoint**: The test host can distinguish cookie issuance and validation from header-injected identity so story acceptance behavior can be tested end to end.

---

## Phase 3: User Story 1 - Resume a Google Sign-In (Priority: P1) 🎯 MVP

**Goal**: A successful Google sign-in remains usable across tab/browser restarts and ordinary inactivity, with a fixed 30-day maximum lifetime.

**Independent Test**: Issue the application cookie, verify it is persistent and valid across client/browser-session recreation before its expiry, verify ordinary requests do not renew its expiry, and verify an expired/invalid cookie cannot access protected data.

### Tests for User Story 1

- [X] T002 [US1] Add app integration tests for persistent cookie issuance, 30-day absolute expiry without sliding renewal, and rejection after expiration in `tests/TypingNeko.App.Tests/GoogleAuthenticationTests.cs`

### Implementation for User Story 1

- [X] T003 [US1] Configure `TypingNeko.Auth` for a 30-day ticket lifetime with sliding expiration disabled, and issue persistent authentication properties with the same absolute expiry in both the Google OIDC challenge and Development sign-in flow in `src/TypingNeko.App/Program.cs`

**Checkpoint**: Story 1 passes independently: same authenticated workspace survives browser restart and ordinary inactivity before day 30; after day 30 or with an invalid ticket, protected requests require Google sign-in.

---

## Phase 4: User Story 2 - Sign Out or Change Google Account (Priority: P2)

**Goal**: Local sign-out ends TypingNeko access, and the next Google authentication allows explicit account selection without leaking the previous workspace.

**Independent Test**: Sign out using the cookie-backed session, confirm the cookie is cleared and protected routes reject it, then begin a Google challenge and verify the account-selection prompt; authenticate a second test identity and verify it resolves only to its own workspace.

### Tests for User Story 2

- [X] T004 [US2] Add cookie-backed sign-out, Google account-selection prompt, and post-sign-out workspace-isolation integration tests in `tests/TypingNeko.App.Tests/GoogleAuthenticationTests.cs`

### Implementation for User Story 2

- [X] T005 [US2] Ensure local sign-out clears the persistent application cookie and the next Google OIDC challenge requests account selection, while preserving the existing local-only logout semantics, in `src/TypingNeko.App/Program.cs`

**Checkpoint**: Story 2 passes independently: the old cookie cannot access protected routes after logout, the next Google challenge offers account selection, and a different identity only sees its own workspace.

---

## Phase 5: Polish & Cross-Cutting Concerns

**Purpose**: Keep operator/user-facing guidance aligned with the selected authentication policy and run the complete verification suite.

- [X] T006 [P] Update `README.md` to document the 30-day fixed sign-in lifetime, account chooser after local sign-out, and the durable Data Protection key-ring prerequisite for cookies surviving deployments
- [X] T007 Run the authentication integration suite and the documented quickstart scenarios in `tests/TypingNeko.App.Tests/GoogleAuthenticationTests.cs` and `specs/007-remembered-google-session/quickstart.md`, fixing any failures relevant to remembered sign-in

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No work required; the app, tests, and authentication provider are already initialized.
- **Foundational (Phase 2)**: T001 enables cookie-level tests and must complete before either story's acceptance tests.
- **User Stories (Phase 3+)**: Depend on T001. Implement in priority order; US2 also follows US1 because both change authentication flow in `Program.cs` and share the authentication integration-test file.
- **Polish (Phase 5)**: T006 can run independently after planning; T007 depends on T001–T005 and the documentation/quickstart updates.

### User Story Dependencies

- **US1 (P1)**: Can start after T001; no dependency on another user story. This is the MVP.
- **US2 (P2)**: Can start after T001, but execute after US1 to avoid conflicts in the shared authentication configuration and tests. Its behavior depends on US1 issuing the persistent app cookie.

### Within Each User Story

- Add the story-specific acceptance tests before implementation and verify they expose the missing behavior.
- Implement the authentication behavior only after its test task.
- Complete the story checkpoint before moving to the next priority.

## Parallel Opportunities

- T006 (`README.md`) can be done in parallel with implementation because it edits a separate file.
- User stories share `Program.cs` and `GoogleAuthenticationTests.cs`; implement them sequentially to avoid same-file conflicts.
- No database/model tasks or migrations are required.

## Parallel Example: User Story 1

```text
Task: T002 Add persistent-cookie and absolute-expiration integration tests in tests/TypingNeko.App.Tests/GoogleAuthenticationTests.cs
Task: T006 Update authentication policy guidance in README.md
```

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Complete T001 to enable end-to-end cookie verification.
2. Add and run T002; confirm it demonstrates the missing persistent-cookie and fixed-expiration behavior.
3. Complete T003 and rerun Story 1 integration tests.
4. Stop at the US1 checkpoint: learners can return across browser restarts until the 30-day fixed expiry.

### Incremental Delivery

1. Complete T001 and User Story 1 (T002–T003) for the MVP.
2. Add User Story 2 (T004–T005) for local sign-out and safe account switching.
3. Complete documentation and full validation (T006–T007).

## Notes

- Each checklist task includes a sequential ID, required story label where applicable, and a concrete repository path.
- `[P]` appears only on work that touches a separate file and does not depend on incomplete implementation tasks.
- No database schema, new service, Google token storage, or new package is needed.
