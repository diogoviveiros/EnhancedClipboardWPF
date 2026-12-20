# Spec Delta

## Purpose

Defines the Quick-Capture (`Win + Alt + C`) workflow for saving highlighted content—or falling back to current clipboard contents—as a sanitized, self-contained template without interrupting the user's active application.

## ADDED Requirements

### Requirement: Sequence-verified Quick-Capture of highlighted content
When the user presses the Quick-Capture hotkey (`Win + Alt + C`), SmartClipboard SHALL wait for modifier keys to release, trigger copy in the foreground window, and monitor clipboard sequence updates (up to ~400 ms) rather than relying on a blind sleep, saving newly copied rich HTML or plain text immediately with an auto-generated title (~40 characters).

#### Scenario: Highlighted HTML email is captured with sanitized inline images
- **WHEN** the user highlights a formatted Outlook paragraph containing a local temp signature image and presses `Win + Alt + C`
- **THEN** SmartClipboard captures the HTML and plain text, converts the local image to a base64 data URI, sanitizes the HTML, saves a new Rich Text template with an auto-generated title, and displays a non-focus-stealing toast with **Edit** and **Undo** actions

#### Scenario: Highlighted plain text in terminal or code editor saves as Plain Text mode
- **WHEN** the user highlights plain text in VS Code or Terminal (no HTML clipboard format present) and presses `Win + Alt + C`
- **THEN** SmartClipboard saves the entry with Paste Mode set to `Plain Text / Code` and shows the confirmation toast

### Requirement: Fallback to current clipboard when nothing is selected
If sending copy does not produce a new clipboard sequence within the timeout, Quick-Capture SHALL fall back to saving the current clipboard's text or HTML content with a toast explicitly labeled **"Saved from clipboard"** (with **Edit** and **Undo** actions), or report nothing to capture if the clipboard holds no text/HTML.

#### Scenario: Pressing Quick-Capture with no selection saves current clipboard item
- **WHEN** the user has text already on the clipboard, has nothing highlighted in the active window, and presses `Win + Alt + C`
- **THEN** SmartClipboard saves the current clipboard content as a new template and displays a **"Saved from clipboard"** floating toast with **Edit** and **Undo** buttons

#### Scenario: Clicking Undo on a Quick-Capture toast deletes the captured template
- **WHEN** the user clicks **Undo** on the Quick-Capture confirmation toast
- **THEN** the newly captured template is removed immediately from storage

### Requirement: Non-destructive Quick-Capture clipboard restoration
When Quick-Capture succeeds via copying a new selection and **Clipboard Preservation** is enabled, SmartClipboard SHALL restore the user's prior clipboard contents after capture completes.

#### Scenario: Prior clipboard item survives selection Quick-Capture
- **WHEN** the user had `prior-token` on the clipboard, highlights a paragraph in Outlook, and presses `Win + Alt + C`
- **THEN** the paragraph is saved as a new template and the Windows clipboard is restored back to `prior-token`
