# Quickstart: Add Vocabulary Tag

## Primitives

- Sign in to the application.
- Open **Settings**.
- Locate **Vocabulary tags**.

## Validate successful keyboard addition

1. Enter `chess` in **Add a tag**.
2. Confirm the **Add tag** button becomes enabled without moving focus.
3. Press Enter.
4. Confirm `chess` appears in the tag list once.
5. Confirm the add-tag field is cleared.
6. Reload Settings.
7. Confirm `chess` remains configured.

## Validate button addition

1. Enter `reading-list`.
2. Select **Add tag**.
3. Confirm `reading-list` appears once and the field clears.

## Validate rejection behavior

1. Submit whitespace or leave the field empty.
2. Confirm no tag is added and no false success is shown.
3. Enter a name already in the list with different capitalization or surrounding whitespace.
4. Confirm a duplicate-name error is shown and the list is unchanged.
5. Enter 101 characters.
6. Confirm a length error is shown and the list is unchanged.

## Validate pending protection

1. Submit a valid tag.
2. Activate Enter or the button repeatedly before the operation completes.
3. Confirm only one tag entry is created.

## Automated validation

Run the application tests:

```powershell
dotnet test tests/TypingNeko.App.Tests/TypingNeko.App.Tests.csproj --configuration Release
dotnet test tests/TypingNeko.Application.Tests/TypingNeko.Application.Tests.csproj --configuration Release
```

Expected outcome: the Settings component test verifies immediate input binding and successful tag addition, and existing service tests continue to verify validation and learner isolation.
