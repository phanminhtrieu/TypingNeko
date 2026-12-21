# Research: Start Daily Practice

## Decision 1: Keep the existing Daily Practice room-selection route

- **Decision**: The home-screen start action navigates to `/daily` without a room identifier. Reuse the existing Daily Practice room-choice UI and add a room-selection transition: selecting a room starts today's practice immediately if a section exists for today; if not, navigate to that room's schedule with today's date selected.
- **Rationale**: The current `/daily` room choices and room-specific schedule already exist. The daily service exposes a section lookup and session start operations. Reusing these keeps the change focused and avoids duplicating the room/date rules. The clarified fallback preserves a way to choose a past date if today's section is empty.
- **Alternatives considered**: Always show the room schedule and require an extra start action. Rejected because clarification A explicitly asks to start immediately when today's section is available. Start an empty session or borrow words from another date when today's section is missing. Rejected because daily sections are date-specific and empty days must not be filled from elsewhere.

## Decision 2: Reuse the existing section and session operations

- **Decision**: After a room is chosen, use the existing daily schedule/section availability for that room's local current date to decide whether to start the current date's session or navigate to the normal schedule with `date=today`.
- **Rationale**: The app already enforces local-calendar availability and room scoping on the daily schedule and `DailyPracticeService.StartAsync`. Calling the existing operation avoids reimplementing date eligibility or session lifecycle behavior.
- **Alternatives considered**: Add a new endpoint, data entity, or alternate practice flow. Rejected because the existing page and service already expose the necessary room-scoped state transitions.

## Decision 3: Use the existing no-background app asset

- **Decision**: Reference `src/TypingNeko.App/wwwroot/images/start-no-background.svg` through the app's asset helper.
- **Rationale**: The requested image already exists inside the web app's static asset tree and removes the white background of the previous image. Standard static asset handling includes it in local runs and publish/container builds, so no generated copy target or extra Docker input is needed.
- **Alternatives considered**: Reference a root-relative URL or filesystem path. Rejected because neither ensures that the asset is included and served by the app in production. Recreate the artwork in CSS. Rejected because the request specifies the supplied artwork.

## Decision 4: Make the artwork an accessible navigation action and center responsively

- **Decision**: Present the artwork as a single discoverable, keyboard-activatable navigation control to `/daily`, give the control a purpose-revealing accessible name, and size/center it responsively without distortion.
- **Rationale**: The user expects a click-to-start affordance, while the specification requires equivalent keyboard and assistive-technology operation. A link preserves browser navigation semantics and supports direct access to the existing route.
- **Alternatives considered**: Render an unlabelled decorative image with a pointer-only click handler. Rejected because it is not an accessible or semantically reliable action. Stretching the SVG to fill the former panel. Rejected because the SVG is a compact logo-like artwork with a white canvas and would distort or produce excess empty space.

## Decision 5: Preserve existing dashboard room practice entry points

- **Decision**: Remove only the specified old hero panel/decorative lettering; retain existing room cards, room-scoped Practice and Daily Practice links, refresh behavior, and progress content unless the design implementation needs layout-only adjustments.
- **Rationale**: FR-009 and the out-of-scope section explicitly preserve current room-based practice and daily scheduling behavior.
- **Alternatives considered**: Replace the entire dashboard with only a start image. Rejected because the request only targets the black box and preserving existing pathways is required.

## Verified repository context

- The home screen is the authenticated `/` route in `src/TypingNeko.App/Components/Pages/Home.razor`; its dark hero panel and decorative Aa are in `src/TypingNeko.App/wwwroot/app.css`.
- `src/TypingNeko.App/Components/Pages/DailyPractice.razor` already handles `/daily` with no `groupId` as room selection and uses room-specific navigation when a room is chosen.
- The requested `start-no-background.svg` already resides in `src/TypingNeko.App/wwwroot/images/` and is included by the app's default static asset pipeline.
- Home UI tests live in `tests/TypingNeko.App.Tests/ComponentsTests.cs`. Daily schedule service tests live in `tests/TypingNeko.Application.Tests/DailyPracticeTests.cs`.
- The repo's constitution file contains unfilled template placeholders; it supplies no project-specific gates. The plan therefore applies standard existing project practices: keep the feature scoped, preserve behavior, and validate through focused UI tests and build/test checks.
