# Quickstart Validation: Post-Round Word Retry

## Prerequisites

- .NET 10 SDK and Node.js installed.
- TypingNeko dependencies restored and a local development workspace with at least one synced room containing two or more eligible words.
- The current user can sign in and open the typing practice page.

## Run

From the repository root:

1. Restore and build the solution with `dotnet restore TypingNeko.slnx` and `dotnet build TypingNeko.slnx`.
2. Start the app with `dotnet run --project src/TypingNeko.App/TypingNeko.App.csproj` and open the HTTPS URL printed by ASP.NET Core.
3. Run focused browser-module tests with `node --test tests/TypingNeko.App.Tests/TypingRoundStateTests.mjs` (to be added during implementation).
4. Run focused application tests with `dotnet test tests/TypingNeko.App.Tests/TypingNeko.App.Tests.csproj` and `dotnet test tests/TypingNeko.Application.Tests/TypingNeko.Application.Tests.csproj`.
5. Run the full suite with `dotnet test TypingNeko.slnx`.

## Validation scenarios

### Scenario 1: Keyboard select then confirm

1. Start a regular practice round with at least two words and correctly type the first word.
2. Verify only the existing context is shown and the practice screen remains unblurred.
3. Press Space; verify the centered Retry/Not retry overlay appears and the screen behind it is blurred.
4. Verify Not retry is selected by default; press Right Arrow and verify the word is confirmed without entering the retry list.
5. Complete another word, review its context, press Space, then press Left Arrow; verify Retry becomes selected but practice does not advance.
6. Press Left Arrow again and verify the choice confirms and the next initial-round word appears. Space should also confirm the currently selected choice.

**Expected result**: Not retry is the default and Right Arrow confirms it. Left Arrow first selects Retry and a second Left Arrow confirms it; Space confirms the current selection. Switching to the opposite choice does not confirm it.

### Scenario 2: Retry list and one follow-up round

1. In a round with at least three words, confirm Retry for two words and Not retry for the remaining word(s).
2. Finish all initial-round decisions.
3. Complete the follow-up pass.

**Expected result**: The follow-up pass contains only the two confirmed words, once each, in their initial practice order. They do not prompt another retry decision. The existing completion summary appears after the retry pass.

### Scenario 3: Empty retry list

1. Complete every initial-round word and confirm Not retry for each.

**Expected result**: No empty retry pass appears; the existing completion summary is shown immediately after the final decision.

### Scenario 4: Pointer/touch and accessibility

1. Repeat a completed-word decision using only pointer/touch controls.
2. Inspect keyboard focus and accessible selected/pressed state at each decision stage.
3. Repeat at desktop and narrow/mobile viewport widths and with reduced motion enabled.

**Expected result**: Each option can be selected and explicitly confirmed; focus and state are perceivable; context and centered typing prompt remain accessible without layout displacement.

### Scenario 5: Daily Practice completion

1. Start a Daily Practice section with at least one word and mark it for retry.
2. Verify the section is not marked completed after the initial pass.
3. Finish the retry pass and return to the schedule.

**Expected result**: The existing assignment and practice session are used; the daily section becomes completed only after the retry pass, and daily summary counts retain their current distinct-word semantics.

## References

- Interaction semantics and accessibility: [contracts/typing-round-interaction.md](contracts/typing-round-interaction.md)
- Transient round state and transitions: [data-model.md](data-model.md)
