# Home Daily Practice Entry Contract

This UI contract specifies the home entry and the existing destination flow. It adds no public HTTP API.

## Home entry

- The authenticated home screen presents the supplied start artwork as a single primary entry action, visually centered in the available main content area.
- The artwork asset is `images/start-no-background.svg` within the app's static assets.
- Activating the action by pointer or keyboard navigates to `/daily` without a room identifier.
- The action exposes a purpose-revealing accessible name, such as “Start daily practice.” The image may use an empty alternative text when the enclosing control already has the accessible name.
- The artwork remains proportionate and usable at narrow and wide viewport sizes. If the image fails to load, its text alternative/control name remains available.

## Room selection and destination

- `/daily` without a `groupId` displays the learner's available room choices using existing room membership behavior.
- If there are no choices, the page displays the existing explanatory empty state and does not enter a room schedule.
- Choosing a room with an available section for today immediately starts that room's today's practice session; no separate schedule-page start action is required.
- Choosing a room without an available section for today opens `/daily?groupId={encoded-room-id}&date={today}` and displays that room's schedule with today selected, so the learner can choose another available date.
- In either outcome, room vocabulary and progress remain isolated to the selected room; the transition does not borrow words from other rooms or dates.
- Existing room-based Practice links and all daily schedule behavior remain unchanged.
