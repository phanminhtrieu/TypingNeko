# Data Model: Start Daily Practice

This feature introduces no new persisted data or domain entities. It changes the home-screen navigation entry and reuses the existing room and Daily Practice schedule data.

## Existing entities used

### Practice Room

- **Representation**: Existing room choice supplied to the Daily Practice UI.
- **Relevant attributes**: room identifier, display name, membership/availability, vocabulary count.
- **Relationship**: Selecting one room navigates to its existing room-scoped Daily Practice schedule.
- **Validation**: The selected room must be one of the learner's available room choices; existing route behavior handles unavailable room identifiers.

### Daily Practice Entry

- **Representation**: A transient UI navigation action on the home screen; not persisted.
- **Relevant attributes**: accessible action name, artwork asset, destination route `/daily`.
- **State transitions**: Home screen → room selection → (today's section exists) today's practice session; otherwise → selected room's Daily Practice schedule with today selected.

## Persistence and state

- No schema, migration, or persistence changes are required.
- Room membership, vocabulary, date schedule, and progress remain governed by existing feature behavior.
