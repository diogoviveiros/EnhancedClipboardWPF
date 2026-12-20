# Spec Delta

## Purpose

Defines SmartClipboard's persistent local storage for templates, ensuring fast metadata retrieval for the Template Picker, on-demand loading of rich payloads with inline images, independent pin ordering, and undoable deletion.

## ADDED Requirements

### Requirement: Persistent template storage with self-contained inline images
The system SHALL persist each template with a unique ID, title, tags, Paste Mode, variable-parsing flag, plain-text preview, plain-text body, HTML body (with inline images embedded as base64 data URIs), variable definitions, pinned flag, sort order, and timestamps in an atomic local database at `%LocalAppData%\SmartClipboard\smartclipboard.db`.

#### Scenario: Saving a rich template preserves inline images self-contained
- **WHEN** a user saves a Rich Text template containing an inline image
- **THEN** the template is stored atomically with the image embedded as a base64 data URI inside its HTML body and survives deletion of the original image file on disk

#### Scenario: Schema initializes cleanly on first run
- **WHEN** SmartClipboard starts with no existing database file
- **THEN** the system creates `%LocalAppData%\SmartClipboard\smartclipboard.db` at the current schema version and initializes empty template storage without error

### Requirement: Lightweight metadata listing separated from body loading
The storage layer SHALL return lightweight template summaries (excluding full HTML bodies) for Template Picker display and fetch full HTML and plain-text bodies only when a template is selected for pasting or editing.

#### Scenario: Listing templates excludes large HTML blobs
- **WHEN** the Template Picker loads the template list from a store containing templates with multi-hundred-kilobyte base64 email signatures
- **THEN** the listing returns only metadata and plain-text previews in under 5 ms without reading full HTML bodies into memory

### Requirement: Independent ordering for pinned and unpinned templates
The storage layer SHALL maintain pinned templates ahead of unpinned templates and persist reordering within the pinned group independently of the unpinned group.

#### Scenario: Reordering pinned templates does not disturb unpinned order
- **WHEN** the user reorders two Pinned Templates
- **THEN** their updated sort order persists across restarts while all unpinned templates remain below the pinned group in their original relative order

### Requirement: Undoable template deletion
Deleting a template SHALL support immediate restoration via an Undo action before permanent removal.

#### Scenario: User restores a deleted template via Undo
- **WHEN** the user deletes a template and clicks **Undo** before the confirmation toast expires
- **THEN** the template is restored in full with its original title, tags, pinned state, sort order, and body intact
