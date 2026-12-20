# Spec Delta

## Purpose

Defines non-destructive snapshotting and delayed restoration of the user's Windows clipboard so pasting or quick-capturing templates does not disrupt their prior clipboard contents.

## ADDED Requirements

### Requirement: Common-format clipboard snapshot with size guard
When **Clipboard Preservation** is enabled, SmartClipboard SHALL snapshot common Windows clipboard formats—Plain Text, HTML, RTF, Bitmap/Image, and FileDrop—up to a ~10 MB total payload cap before modifying the clipboard, skipping unsupported private OLE formats without failing.

#### Scenario: Prior clipboard text, HTML, or image is restored after pasting a template
- **WHEN** the user copies a screenshot or formatted text, pastes a SmartClipboard template into Outlook, and later presses `Ctrl + V`
- **THEN** the user's prior screenshot or formatted text is back on the clipboard

#### Scenario: Oversized clipboard payload above cap is skipped safely
- **WHEN** the user's clipboard contains a 40 MB bitmap exceeding the ~10 MB snapshot cap and pastes a template
- **THEN** SmartClipboard pastes the template normally without crashing or spiking memory and skips restoring the oversized item

### Requirement: Configurable restore delay for asynchronous paste consumers
SmartClipboard SHALL wait for the configured restore delay (default `450 ms`) after dispatching `Ctrl + V` before restoring the snapshot so asynchronous consumers such as Teams, Outlook, and VS Code finish reading the pasted template first.

#### Scenario: Slow Electron target reads pasted template before restoration runs
- **WHEN** the user pastes a template into Microsoft Teams with the default `450 ms` restore delay
- **THEN** Teams receives the resolved SmartClipboard template rather than the restored previous clipboard item

### Requirement: Respect Settings toggle for Clipboard Preservation
When the user disables **Preserve previous clipboard item** in Settings, SmartClipboard SHALL leave the resolved pasted template on the clipboard without restoring prior contents.

#### Scenario: Disabled preservation leaves pasted template on clipboard
- **WHEN** **Preserve previous clipboard item** is disabled in Settings and the user pastes a template
- **THEN** the pasted template remains on the Windows clipboard after pasting
