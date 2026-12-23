# Feature Specification: Remembered Google Sign-In

**Feature Branch**: `007-remembered-google-session`

**Created**: 2026-12-21

**Status**: Draft

**Input**: User description: "I want to store user information in session storage because I dont want to login again each timeout or close the tab (now our system just can login via Google)."

## Clarifications

### Session 2026-12-21

- Q: What sign-in expiration policy should the spec require? → A: 30-day fixed expiration; activity does not extend it.
- Q: What should happen at the next Google sign-in after TypingNeko sign-out? → A: Always show the Google account chooser.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Resume a Google Sign-In (Priority: P1)

As a learner who has already signed in with Google, I want my sign-in to remain available after an ordinary timeout or closing and reopening a tab so that I can return to TypingNeko without repeating Google sign-in.

**Why this priority**: Repeated sign-in interrupts practice and is the central problem described by the user.

**Independent Test**: Sign in with Google, close the tab, reopen the app, and verify that the same account can continue without another Google sign-in. Repeat after an ordinary application inactivity timeout.

**Acceptance Scenarios**:

1. **Given** a learner has signed in with Google and their remembered sign-in remains valid, **When** they close and reopen the app, **Then** they return as the same authenticated user without being asked to sign in again.
2. **Given** a learner has signed in and the app has been inactive long enough for an ordinary session timeout, **When** they return while their remembered sign-in remains valid, **Then** the app restores access to the same user's workspace without requiring another Google sign-in.
3. **Given** the remembered sign-in has been explicitly ended in TypingNeko or has reached 30 days since authentication, **When** the learner opens a protected area, **Then** the app requires Google sign-in before showing protected information.

### User Story 2 - Sign Out or Change Google Account (Priority: P2)

As a learner, I want to explicitly sign out and safely switch accounts so that another person using the same browser cannot continue as me.

**Why this priority**: Persistent sign-in must not remove the user's ability to end access or protect a shared device.

**Independent Test**: Sign in, sign out, and verify protected pages require a new sign-in; then sign in with a different Google account and verify only that account's workspace is shown.

**Acceptance Scenarios**:

1. **Given** a learner is signed in, **When** they choose sign out, **Then** the remembered sign-in is ended and protected pages require authentication.
2. **Given** one learner has signed out, **When** a different Google account signs in on the same browser, **Then** the app shows only the second account's workspace and does not restore the first account's identity.
3. **Given** saved sign-in state is unavailable or invalid, **When** the learner opens the app, **Then** the app falls back to Google sign-in and does not treat saved profile information alone as proof of identity.
4. **Given** the learner has signed out of TypingNeko and one or more Google accounts remain signed in with Google, **When** they start the next TypingNeko sign-in, **Then** Google presents the account chooser so they can select the intended account.

### Edge Cases

- The learner closes and reopens a tab while a remembered sign-in is still valid; the same account is restored.
- The learner returns after inactivity; a routine timeout does not unexpectedly discard a still-valid remembered sign-in.
- The learner explicitly signs out; the remembered state is no longer accepted for protected access.
- The learner signs out in TypingNeko or the remembered sign-in reaches its fixed 30-day expiration; the learner must authenticate again.
- Google-side account revocation or disablement occurs while a local TypingNeko session is already active; it is not detected until the next Google authentication attempt.
- Another person uses the same browser after sign-out; no prior user's workspace or identity is exposed.
- The learner signs out locally while remaining signed in to Google; the next TypingNeko sign-in still offers account selection rather than silently choosing the previous account.
- The browser cannot preserve the remembered sign-in or its contents are invalid; access fails closed and the learner can sign in again.
- The learner's profile information changes at Google; the app uses the current verified identity information after authentication rather than trusting stale saved profile details.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The system MUST continue to support Google as the sign-in provider.
- **FR-002**: After a successful Google sign-in, the system MUST allow the learner to return as the same authenticated user after closing and reopening a tab, provided the remembered sign-in has not been explicitly ended in TypingNeko or reached its 30-day expiration.
- **FR-003**: An ordinary application inactivity timeout MUST NOT by itself require the learner to repeat Google sign-in while the remembered sign-in remains valid.
- **FR-004**: The system MUST require a valid authenticated identity before displaying protected user or workspace information; saved profile information alone MUST NOT grant access.
- **FR-005**: The system MUST provide a sign-out action that ends remembered access, and subsequent protected access MUST require authentication.
- **FR-006**: When a different Google account signs in after sign-out, the system MUST display only that account's information and MUST NOT restore another user's identity or workspace.
- **FR-007**: When the remembered sign-in is missing, invalid, ended in TypingNeko, or expired, the system MUST deny protected access until the learner signs in again and MUST provide a clear path to do so.
- **FR-008**: The system MUST expire a remembered sign-in 30 days after successful authentication, regardless of activity, and MUST end it earlier when the learner signs out in TypingNeko. Ordinary inactivity alone MUST NOT end the sign-in before the 30-day expiration. Google-side account revocation or disablement MUST be handled on the next Google authentication attempt; it is not checked continuously during an active TypingNeko sign-in.
- **FR-009**: After a learner signs out of TypingNeko, the next Google sign-in attempt MUST present Google's account chooser, allowing selection among accounts already signed in with Google.

### Key Entities *(include if feature involves data)*

- **Remembered Sign-In**: The continued association between a learner and a successfully authenticated Google identity, subject to local sign-out and a fixed 30-day expiration; Google-side revocation is handled at the next Google authentication attempt.
- **Google Identity**: The verified account used to authenticate a learner and identify the correct TypingNeko workspace.
- **User Workspace**: The protected personal information and learning data available only to the corresponding authenticated Google identity.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: In all acceptance tests, a learner with a valid remembered sign-in can close and reopen a tab and reach the same account without another Google sign-in.
- **SC-002**: In all acceptance tests, an ordinary inactivity timeout alone does not force a Google sign-in when the remembered sign-in remains valid.
- **SC-003**: In all acceptance tests, explicit TypingNeko sign-out immediately prevents subsequent protected requests, and a remembered sign-in expires 30 days after authentication even if it has been active; access then requires Google sign-in again.
- **SC-004**: In all account-switching tests, no workspace or profile data belonging to the previous account is shown after another account signs in.
- **SC-005**: At least 90% of learners in usability testing can find the sign-out action and understand when they will need to sign in again.
- **SC-006**: In all post-sign-out sign-in tests, Google presents its account chooser before establishing the next TypingNeko session, and the selected account's workspace alone is shown.

## Assumptions

- Google remains the only supported sign-in provider; this feature changes the continuity of sign-in, not the available identity providers.
- The underlying need to remain signed in after closing a tab takes precedence over the request's mention of session storage: tab-lifetime session data alone does not satisfy persistence across tab closure. Use the existing protected server-side authentication cookie rather than browser-stored profile data.
- Remembered sign-in has a fixed 30-day lifetime from successful authentication, is not extended by activity, and can be ended earlier by signing out in TypingNeko. Google-side account disablement/revocation is not detected continuously; it is handled when Google is contacted for a subsequent authentication.
- Sensitive Google credentials and tokens are not needed to restore the learner's application identity; protected access must continue to depend on a valid authenticated session.
- Existing account/workspace ownership rules continue to apply and are not changed by remembered sign-in.

## Out of Scope

- Adding sign-in providers other than Google.
- Changing account registration, workspace ownership, or learner data retention rules.
- Continuously detecting Google-side account revocation during an already-issued TypingNeko sign-in.
- Keeping access valid after explicit local sign-out or the 30-day security expiration.
- Persisting Google API access or refresh tokens for use with Google services.