# Quickstart: Validate Start Daily Practice

## Prerequisites

- .NET SDK version required by the solution.
- A browser and a test account with access to the application.
- At least one available Hypothesis room with a section today for the auto-start path; another room with no section today for the timetable fallback; optionally use an account with no rooms to validate the empty state.

## Run locally

Use the configured HTTPS launch profile: `dotnet run --project src/TypingNeko.App/TypingNeko.App.csproj --launch-profile https`. The profile serves HTTPS at `https://localhost:7159` (and also configures an HTTP endpoint); use the HTTPS address for browser checks.

## Automated validation

From the repository root:

1. Run the application test project: `dotnet test tests/TypingNeko.App.Tests/TypingNeko.App.Tests.csproj`.
2. Build the solution: `dotnet build TypingNeko.slnx`.
3. Run `git diff --check` to detect whitespace errors.

Expected outcomes:

- The home component tests confirm a labeled start action targeting `/daily`, and existing room-practice links remain present.
- The Daily Practice room-selection tests confirm that a room with today's section starts a session immediately, a room without today's section opens its schedule with today selected, and the no-room state is communicated.
- The solution builds with `wwwroot/images/start-no-background.svg` included in published static assets.

## Manual end-to-end scenarios

1. Sign in and open the home screen at a wide viewport. Confirm the former dark hero is replaced by the centered start artwork and surrounding dashboard functionality remains available.
2. Tab to the start action and activate it with Enter or Space according to its semantic control. Confirm navigation to the room-selection screen at `/daily`.
3. Choose a room with a section today. Confirm today's session starts immediately and contains only that room's words.
4. Choose a room without a section today. Confirm its schedule opens with today selected and allows choosing another available date without borrowing words from other dates or rooms.
5. Return to the home screen and verify the existing room-based Practice action still reaches its previous flow.
6. At a narrow viewport, repeat the entry action and confirm the artwork is centered, proportionate, and operable.
7. With an account that has no available rooms, open `/daily` and confirm an explanatory empty state appears rather than a blank page or room schedule.
8. Publish/run the app using the deployment path used by the project and confirm `images/start-no-background.svg` loads there, not only in the source checkout.

See [the UI contract](contracts/home-daily-entry.md) for route and accessibility expectations and [the data model](data-model.md) for reused entities and state.
