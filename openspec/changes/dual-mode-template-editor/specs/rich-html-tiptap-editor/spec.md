# Spec Delta

## Purpose

Defines the Template Editor's dual-mode authoring experience: a native Fluent formatting toolbar driving an offline rich-HTML canvas (with base64 inline images and an Edit HTML Source escape hatch) paired with a native monospace Plain Text / Code editor.

## ADDED Requirements

### Requirement: Native Fluent formatting toolbar with real point sizes
In Rich Text mode, the Template Editor SHALL present a single Fluent formatting toolbar supporting text styles (`Paragraph` / `Heading`), font family, point font sizes (`8pt`–`72pt`), bold, italic, underline, text and highlight colors, bulleted and numbered lists, hyperlinks, inline images, and overflow actions for alignment, indentation, clear formatting, and **Edit HTML Source**.

#### Scenario: Selecting a point font size applies real CSS points
- **WHEN** the user highlights text and selects `14pt` in the font size selector
- **THEN** the selected text renders at `14pt` and serializes with `14pt` styling rather than legacy HTML indices (`1`–`7`)

### Requirement: Offline rich-HTML fidelity with base64 inline images
Rich Text authoring SHALL work completely offline with zero network requests, preserve tables, hyperlinks, lists, and inline styles, and embed inserted or pasted local images directly as base64 `data:` URIs inside the HTML body.

#### Scenario: Inserting a local signature image embeds base64 inline
- **WHEN** the user inserts a PNG signature via the toolbar image picker or pastes a screenshot from the clipboard
- **THEN** the image renders inline in the canvas and is stored as a base64 `data:image/png;base64,...` URI inside the template's HTML body

### Requirement: Plain Text / Code mode and Edit HTML Source escape hatch
Switching **Paste Mode** to `Plain Text / Code` SHALL display a native monospace text editor without rich-text toolbar clutter, and in Rich Text mode the overflow **Edit HTML Source** toggle SHALL allow inspecting and directly editing the template's sanitized HTML markup.

#### Scenario: Toggling Edit HTML Source round-trips manual markup cleanup
- **WHEN** a user opens **Edit HTML Source** in Rich Text mode, adjusts a table attribute, and switches back to the visual editor
- **THEN** the updated HTML is sanitized and rendered immediately in the visual canvas

#### Scenario: Switching from Rich Text to Plain Text preserves plain-text content safely
- **WHEN** a user switches a Rich Text template to `Plain Text / Code` mode
- **THEN** the plain-text representation populates the monospace editor and the rich formatting toolbar hides
