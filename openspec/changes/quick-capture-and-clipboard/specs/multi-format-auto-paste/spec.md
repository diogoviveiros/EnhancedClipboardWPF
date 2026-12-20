# Spec Delta

## Purpose

Defines focus-preserving automated pasting of resolved Rich Text and Plain Text templates into standard and elevated Windows applications with multi-format clipboard payloads.

## ADDED Requirements

### Requirement: Multi-format clipboard payload for Rich Text and Plain Text fallback
When pasting a Rich Text template without plain-text override, SmartClipboard SHALL populate the clipboard with both properly framed `CF_HTML` (UTF-8 byte offsets and fragment markers) and a plain-text fallback; when pasting a Plain Text template or when `Shift + Enter` is used, SmartClipboard SHALL populate plain text only.

#### Scenario: Rich template pastes formatted into Outlook and plain into PowerShell
- **WHEN** the user pastes a Rich Text template containing links, lists, and a base64 image
- **THEN** rich-text targets (Outlook, Teams, Word, browsers) receive full HTML formatting while plain-text targets (PowerShell, Terminal, Notepad) cleanly receive the plain-text fallback

#### Scenario: Force plain-text paste strips HTML payload
- **WHEN** the user triggers paste with `Shift + Enter` on a Rich Text template
- **THEN** SmartClipboard writes only plain text to the clipboard so even rich-text targets paste unformatted text

### Requirement: Focus-preserving auto-paste across normal and Administrator windows
On paste execution, SmartClipboard SHALL hide the Template Picker (unless pinned), return foreground focus to the window that was active before invocation, verify physical modifier keys are released, and dispatch `Ctrl + V` cleanly into both standard and elevated target windows.

#### Scenario: Pasting into an elevated Administrator Terminal succeeds
- **WHEN** the user invokes SmartClipboard from an Administrator PowerShell window and selects a command template
- **THEN** focus returns to the Administrator PowerShell window and the resolved command is pasted at the prompt without dropped keystrokes or stuck `Win`/`Alt` modifiers
