# Spec Delta

## Purpose

Enables users and teams to export selected templates or tags into portable `.sctemplates.json` Template Packs and import shared packs with explicit duplicate handling.

## ADDED Requirements

### Requirement: Portable Template Pack export
Users SHALL be able to export either all templates, specific tags, or individually selected templates into a versioned `.sctemplates.json` file containing each template's metadata, tags, Paste Mode, bodies (including embedded base64 images), and variable definitions.

#### Scenario: Exporting templates filtered by tag
- **WHEN** a user chooses **Export Template Pack**, selects the `Support` tag, and confirms a save path
- **THEN** the system writes a valid versioned `.sctemplates.json` file containing only templates tagged `Support` with all formatting and variable metadata preserved

### Requirement: Preview-checklist import with duplicate conflict resolution
Importing a `.sctemplates.json` Template Pack SHALL present a preview checklist of included templates and allow selecting a duplicate policy—**Keep both as copy** (default), **Skip duplicates**, or **Overwrite matching IDs**—before writing any data.

#### Scenario: Default import keeps both when matching template ID exists
- **WHEN** a user imports a Template Pack containing a template whose ID matches an existing local template using the default **Keep both as copy** policy
- **THEN** the existing local template remains unmodified and the imported template is saved under a new unique ID

#### Scenario: Import with Skip duplicates leaves existing matches untouched
- **WHEN** a user imports a Template Pack with **Skip duplicates** selected
- **THEN** matching templates are skipped while non-matching templates in the checklist are imported

#### Scenario: Invalid or unsupported pack file reports clear error
- **WHEN** a user attempts to import a malformed JSON file or an unsupported future pack schema version
- **THEN** the import aborts without modifying local storage and displays a clear error message
