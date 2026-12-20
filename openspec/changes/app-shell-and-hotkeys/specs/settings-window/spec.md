# Spec Delta

## Purpose

Provides a dedicated, single-instance Settings window and persisted preference store for configuring SmartClipboard's startup, global hotkeys, flyout positioning, clipboard preservation, and data maintenance tools.

## ADDED Requirements

### Requirement: Single-instance Mica Settings window
The application SHALL present all user-configurable options in a dedicated, single-instance resizable window using system Mica styling and grouped settings cards.

#### Scenario: Opening Settings while already open brings existing window to front
- **WHEN** the user opens Settings from the tray menu or Template Picker footer while the Settings window is already open
- **THEN** the existing Settings window is focused and brought to the foreground instead of opening a duplicate window

### Requirement: Persisted preference categories
Settings SHALL expose and persist user preferences for login startup, global hotkeys, Template Picker anchor mode (defaulting to caret with cursor fallback), Clipboard Preservation toggle (enabled by default) with restore delay (default `450 ms`), and entry points for Template Pack export/import and legacy WPF migration.

#### Scenario: Preferences survive application restart
- **WHEN** the user modifies any setting and restarts SmartClipboard
- **THEN** the updated setting values are loaded from `%LocalAppData%\SmartClipboard\settings.json` and applied automatically

#### Scenario: Corrupt settings file falls back cleanly
- **WHEN** `%LocalAppData%\SmartClipboard\settings.json` is missing or contains invalid JSON at startup
- **THEN** SmartClipboard falls back to default preferences without crashing and preserves a backup copy of the unreadable file
