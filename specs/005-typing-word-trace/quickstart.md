# Quickstart: Validate Typing Word Trace

## Prerequisites

- .NET 10 SDK installed.
- Repository dependencies restored.
- A valid signed-in TypingNeko account with a room containing active vocabulary entries.
- To test larger sequence options, enough active entries in the selected room (25, 50, or 100 as applicable).

## Automated checks

From the repository root:

1. Restore dependencies: `dotnet restore TypingNeko.slnx`
2. Run the application test project: `dotnet test tests/TypingNeko.App.Tests/TypingNeko.App.Tests.csproj`
3. Run all tests: `dotnet test TypingNeko.slnx`

Expected: all tests pass, including component checks for the ordered trace, initial state, accessible state semantics, and completed-state rendering.

## End-to-end browser scenarios

Run the app using the local development instructions in `README.md`, sign in, and open a room with multiple practice words.

1. **Initial state**: Start a session. Verify the trace displays the same words in the same order as the session; the first word is current; later words are upcoming; no most-recently-submitted word is shown.
2. **Incorrect attempt**: Enter a wrong response and submit. Verify the typing prompt and trace remain on the same word and no row becomes completed or newly marked submitted.
3. **Successful submission and context pause**: Enter the exact current word. Verify that row is marked submitted/recent, the context step is shown, and the next word is not prematurely marked current. Continue with Space or Enter; verify the submitted row is completed and the next row becomes current.
4. **Long sequence and overflow**: Select 25, 50, or 100 words where the room has enough entries. Verify every row is reviewable in the trace and the current/recent row remains visible as progression advances without moving typing focus.
5. **Restart and new selection**: Restart the session and separately change the word-count selection. Verify the new trace has the new session order, first word current, and no completion/recent marker retained from the previous session.
6. **Completion**: Complete and advance past the final word. Verify all rows are complete, the final submitted word remains identifiable, and no row is marked current on the result view. Verify Tab does not restart from results and Escape performs the restart action.
7. **Keyboard review and shortcuts**: From the typing surface, press Tab and verify focus moves to the trace; use arrow keys and Page Up/Down (plus Home/End where supported) to review rows. Press Tab again and verify normal focus traversal continues without a trap. Press Escape while the typing surface and trace have focus and verify the session restarts and the trace resets.
8. **Responsive layout, scrolling, and accessibility**: Repeat at desktop and narrow viewport widths. Verify no horizontal page overflow, the trace has an accessible label, row states and focus are not communicated by color alone, the scrollbar is visually hidden while pointer/touch/keyboard scrolling still work, and progress changes smoothly reveal the current/recent row without stealing focus. With reduced-motion enabled, verify automatic movement is not smooth.

## Reference

See [the UI behavior contract](contracts/typing-word-trace-ui.md) for precise state and accessibility expectations and [the data model](data-model.md) for derived transient state.
