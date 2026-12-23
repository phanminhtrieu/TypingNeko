# Quickstart: Validate Typing Annotation Comments

## Prerequisites

- .NET 10 SDK and restored repository dependencies.
- SQLite local database (default) or PostgreSQL configuration for provider migration validation.
- A signed-in TypingNeko learner with a connected Hypothesis account and joined room. The room should include: (1) a learner-authored tagged highlight with a comment, (2) a learner-authored highlight with no comment, (3) another author’s matching room annotation, and (4) multiple learner-authored annotations for the same normalized highlighted word with duplicate and distinct comments.
- For daily practice validation, a daily assignment containing a word tied to a known source annotation.

## Automated validation

From the repository root:

```powershell
dotnet restore TypingNeko.slnx
dotnet test TypingNeko.slnx
```

Focused tests should verify:

- Hypothesis response mapping persists the direct annotation body and author identity separately from the highlight text.
- Successful resync updates changed bodies and clears missing/removed bodies; failed sync does not replace the last successful local values.
- Only comments matching the connected Hypothesis identity are returned, with learner/room isolation.
- Ordinary practice returns comments from all matching normalized-text annotations; daily practice returns only the exact assignment source annotation.
- Empty/whitespace comments are excluded; duplicates collapse deterministically; casing, punctuation, and line breaks in distinct text are preserved.
- SQLite and PostgreSQL models/migrations support the nullable body/author fields and preserve existing annotation data.
- Exact input match shows the overlay before Space/Enter; it does not submit, advance, or alter accuracy. Existing Space/Enter submission and context continuation remain unchanged.
- No-comment targets show no empty overlay; retry, target progression, restart, and session replacement clear or restore only the correct comments.
- Overlay rendering treats comments as plain text, does not move the typing prompt or progress UI, supports internal scrolling on narrow viewports, and does not block the word trace or continuation controls.

## Manual end-to-end scenario

1. Run the application locally using the configuration in [README.md](../../README.md).
2. Sign in, connect Hypothesis, sync a room containing the fixture annotations described above, and open the typing practice screen.
3. Type a learner-authored commented word exactly. Verify the floating comment box appears as soon as the final correct character is typed, before pressing Space or Enter. Verify that typing focus remains in place and the centered practice prompt does not move.
4. Press Space or Enter. Verify the existing submission/context behavior occurs without an additional comment-specific step; continue and verify the prior comment disappears before the next item.
5. Practice the no-comment target and verify there is no empty box and progression is unchanged.
6. Practice a word with multiple matching annotations. Verify all distinct comments authored by the connected learner appear once, and another room member’s comment is not shown.
7. Retry a completed word via the word trace; verify its comments reappear only when the retry text exactly matches. Continue and verify return to the suspended target with no stale comment visible.
8. Repeat at desktop and mobile viewport sizes. Verify the overlay remains readable and scrollable without shifting the prompt/progress indicators or obstructing the fixed trace/footer controls.

The item relationships and persistence fields are described in [data-model.md](data-model.md); browser payload and keyboard/UI behavior are specified in [typing-annotation-comments-ui.md](contracts/typing-annotation-comments-ui.md).
