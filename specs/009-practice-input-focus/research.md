# Research: Practice Input Focus

## Existing implementation

- The practice route is `src/TypingNeko.App/Components/Pages/TypingTest.razor`; its active target is a focusable section, not a text input.
- `src/TypingNeko.App/Components/Pages/TypingTest.razor.js` attaches a `keydown` handler to that section in `startPracticeSession`. The first word is mounted before the .NET `OnAfterRenderAsync` code calls `typingArea.FocusAsync()` when `shouldFocus` is set.
- Regular room sessions call `RestartAsync()` from parameter loading when words are available; that method sets `shouldFocus`.
- Daily sessions loaded using `dailySessionId` set the session and words directly in `OnParametersSetAsync` but do not set `shouldFocus`. This accounts for the described dashboard → room choice → daily session entry losing focus.
- Advancing to the next word mounts it in JavaScript and relies on focus remaining on the typing area. Tab deliberately moves focus to the word trace; retry and resume explicitly refocus typing.
- Empty sessions do not initialize the JS keyboard session. Completed sessions render a result area and retain existing result focus behavior.

## Decisions

### Decision: Focus the active target after listener/session initialization on every session entry path

**Rationale**: The session-start lifecycle is shared, but direct daily-session loading bypasses the existing restart path that requests focus. Requesting focus only after the active non-empty JS session is initialized avoids focusing a stale or absent target and keeps the first key available to the installed handler.

**Alternatives considered**:
- Focus on route navigation before word/session data loads: rejected because the target may not exist yet and route transitions can render empty/loading content.
- Make the word itself a text input: rejected because the current interaction is a keyboard-controlled section and changing the input model is outside scope.

### Decision: Preserve deliberate focus changes during active practice updates

**Rationale**: The word trace is intentionally keyboard accessible, and focusing it is a supported navigation behavior. Automatic refocusing on every word render would override user intent. Keep the typing area focused for ordinary word transitions when it still owns focus; do not steal focus from an independently selected control.

**Alternatives considered**:
- Refocus typing after every word transition unconditionally: rejected because it can steal focus from the trace or another control.
- Remove all focus management and rely on browser defaults: rejected because initial focus is currently missing for daily sessions and the first typing key would not reach the section listener.

### Decision: No new persistence or external contract

**Rationale**: Focus ownership is transient browser/UI state. Session data, attempts, scoring, and route parameters need no schema or contract change.

**Alternatives considered**:
- Persisting focus state with the session: rejected because focus is local interaction state and should not survive navigation or visits.

## Validation strategy

- Use existing xUnit/bUnit app tests for any render or session-lifecycle behavior that can be observed without a real browser.
- Use a browser run for actual active-element and keyboard-event behavior, since JavaScript event registration and DOM focus are not proven by a component render alone.
- Include direct room entry, daily-session entry after room selection, next-word advance, deliberate Tab-to-trace focus, empty session, and completion.

## Sources

- `src/TypingNeko.App/Components/Pages/TypingTest.razor`
- `src/TypingNeko.App/Components/Pages/TypingTest.razor.js`
- `src/TypingNeko.App/Components/Pages/Home.razor`
- `src/TypingNeko.App/Components/Pages/DailyPractice.razor`
- `tests/TypingNeko.App.Tests/ComponentsTests.cs`
- `tests/TypingNeko.App.Tests/DailyPracticeRoomSelectionTests.cs`