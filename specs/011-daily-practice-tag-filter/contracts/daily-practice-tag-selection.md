# UI and Application Contract: Daily Practice Tag Selection

This feature uses the existing authenticated Blazor UI and direct application-service calls; it does not add a public HTTP API.

## Room selection and chooser

- Input: selected room ID and current learner identity from the authenticated workspace.
- Available choices: the learner's configured vocabulary tags from the existing tag service.
- Initial selection: every configured tag.
- Per-tag toggle: changes only that tag's pending state.
- Select all: selects every configured tag and is idempotent.
- Confirm: enabled only when the pending set is non-empty; submits the room and selected tags.
- Cancel: abandons pending changes and returns to room choices without starting practice.
- No configured tags: bypass chooser and preserve the existing Daily Practice behavior.

## Service inputs and guarantees

Schedule, section, and start operations accept the selected tag set in addition to the existing learner, room, date, and timezone inputs.

- Validate the selected set against the authenticated learner's configured tags; never accept learner identity from a UI-supplied filter payload.
- Normalize tag values by trimming and case-insensitive comparison.
- Use OR matching: an annotation matches when any annotation tag is present in the selected set.
- Apply identical filtering to schedule availability/counts, section creation/reconciliation, start, and repeat practice.
- Resolve assignments by learner + room + local practice date + canonical selected-set identity.
- Keep existing assignments as legacy all-tags sections and preserve their existing linked sessions/history.

## Navigation continuity

- The selected set must survive room confirmation, schedule week/date changes, start navigation, and the typing page's return-to-schedule link.
- Navigation state is untrusted on every request and must be revalidated for the current learner.
- Returning with the same room/date/tag set resumes its existing assignment and progress; changing the set resolves a different assignment.
