# Daily Mode UI Contract

Daily mode is an authenticated user interface; the feature adds no public HTTP API. The following page and interaction contract is used for component and end-to-end validation.

## Entry and room scope

- Route: `/daily`; optional `groupId` identifies the room/source.
- Without a `groupId`, show the learner's available room choices using the existing room-scoped selection behavior.
- With a valid `groupId`, show that room's Daily schedule. Do not mix entries from another room.
- Provide a dashboard entry point for Daily practice without removing or changing the existing room `Practice` link.

## Schedule view

- Show a week heading and seven date controls, Monday through Sunday.
- Provide accessible previous-week and next-week buttons that shift the displayed range by seven calendar dates per activation. Each click immediately updates the visible header and dates, supports repeated clicks, and keeps address-bar query state synchronized with Blazor navigation state.
- Highlight the selected date and distinguish today, completed dates, dates with available sections, dates with no section, and future locked dates.
- Future dates are disabled controls (not merely visually dimmed); keyboard users cannot activate them.
- Selecting an available today/past date shows a count and Start/Continue/Practice-again action for every eligible annotation created in that selected room on that exact local date. There is no 25-word cap; distinct annotations remain distinct entries even when their highlighted text is identical.
- A date without eligible annotations shows an explanatory empty state and no start action; words from other dates are not borrowed.
- Legacy annotations without a known Hypothesis creation timestamp are not assigned to a day; explain that syncing is needed to refresh source date metadata.
- A completed day remains visibly completed and can be practiced again.

## Practice transition

- Starting opens the existing typing experience with every selected assignment word in stored order, using stable assignment-word IDs and immutable text snapshots.
- The session is associated with the selected assignment; completion updates the date status. Returning to the schedule retains the selected date/week and refreshed status.
- Preserve the existing `/typing?groupId=...` room practice flow and its word-count controls.

## Date and accessibility behavior

- Determine the current date in the browser's IANA timezone; the application service validates the future-date boundary using server time and that timezone. Compute each annotation date interval between consecutive local midnights and convert both boundaries to UTC, including DST-short/long days.
- Use calendar-date operations, with Monday as the first weekday, including month/year and DST transitions.
- Apply week/date changes through Blazor `NavigationManager` query state; stale schedule responses must not replace a more recently requested week.
- Date controls and navigation buttons have accessible names including their date/week meaning; selected and disabled states are exposed programmatically.
