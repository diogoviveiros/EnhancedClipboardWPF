# Spec Delta

## Purpose

Provides an explicit migration workflow in Settings to import saved templates from the legacy `EnhancedClipboardWPF` `ClipboardItems.json` format into SmartClipboard.

## ADDED Requirements

### Requirement: Legacy WPF ClipboardItems.json import
Settings SHALL provide an **Import legacy WPF `ClipboardItems.json`** action that lets the user select a legacy JSON file, converts valid text/HTML entries into SmartClipboard templates, and reports a summary count of imported and skipped items.

#### Scenario: Legacy template markers are converted to new variable syntax
- **WHEN** a user imports a legacy `ClipboardItems.json` entry whose HTML contains `[--&gt;SR Number&lt;--]` or raw `[-->Customer Name<--]`
- **THEN** the imported SmartClipboard template replaces those markers with `{{$SR Number}}` and `{{$Customer Name}}` and populates matching variable metadata

#### Scenario: Legacy entry with local image path is converted to base64
- **WHEN** a legacy HTML entry references an accessible local image file via `<img src="C:\...">` or `file:///`
- **THEN** the migrator reads the image file and embeds it as a base64 `data:` URI inside the imported template's sanitized HTML body

#### Scenario: Legacy File-type entries are skipped gracefully
- **WHEN** a legacy file contains unsupported File-drop entries or malformed items
- **THEN** the migrator skips those entries without aborting the import and reports the number of skipped entries in the completion summary
