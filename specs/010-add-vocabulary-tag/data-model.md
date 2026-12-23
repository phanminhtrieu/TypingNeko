# Data Model: Add Vocabulary Tag

## Existing Entity: Learner Workspace

The learner's workspace already owns the vocabulary-tag configuration.

- `Id`: Learner workspace identifier.
- `VocabularyTagsJson`: JSON array of configured tag names.

No entity or database migration is required.

## Existing Entity: Vocabulary Tag

A vocabulary tag is an entry in the learner's `VocabularyTagsJson` array.

### Rules

- Required: the trimmed name must not be blank.
- Maximum length: 100 characters.
- Unique: matching is case-insensitive and ignores surrounding whitespace.
- Persistence: the complete tag list is serialized back to the learner workspace.

## Request State

The Settings component maintains existing UI state for the add form:

- `newTag`: current text entered in the add field.
- `isBusy`: prevents conflicting or repeated form operations while an update is in progress.
- `message` and `isError`: communicate successful additions or validation/service failures.

No new persisted state is introduced.
