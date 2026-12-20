# Spec Delta

## Purpose

Defines the in-place Fill Variables View inside the Template Picker so users can supply variable values, preview the substituted result, and paste without spawning a modal dialog.

## ADDED Requirements

### Requirement: In-place slide transition to Fill Variables View
When a user activates a template containing one or more Template Variables (`{{$Name}}`), the Template Picker SHALL slide smoothly in-place to the Fill Variables View displaying the Template Title, a `← Back` control, and stacked input controls with the first field auto-focused.

#### Scenario: Selecting a template with variables transitions in-place
- **WHEN** the user presses `Enter` on a template containing `{{$Customer Name}}` and `{{$Timezone}}`
- **THEN** the flyout navigates in-place without opening a separate window and focuses the `Customer Name` input

#### Scenario: Pressing Back or Escape returns to the template list
- **WHEN** the user clicks `← Back` or presses `Esc` inside the Fill Variables View
- **THEN** the flyout slides back to the template list preserving the previous search query

### Requirement: Typed variable controls, defaults, and validation
The Fill Variables View SHALL render each unique variable using its configured control type (`Single-line` text input, `Multi-line` text input, or `Dropdown Choice` selector), pre-filled with any configured default value, and SHALL prevent pasting with inline validation feedback if any **Required** field is blank.

#### Scenario: Dropdown Choice variable pre-selects its default value
- **WHEN** a template defines `{{$Timezone}}` as a Dropdown Choice (`EST`, `CST`, `PST`) with default `CST`
- **THEN** the Fill Variables View displays a dropdown pre-selected to `CST`

#### Scenario: Submitting with a missing Required field highlights the error
- **WHEN** the user attempts to paste while a variable marked **Required** is blank
- **THEN** paste is blocked and an inline validation message highlights the missing required field

### Requirement: Keyboard submission and collapsible native Live Preview
Users SHALL be able to move between fields with `Tab`, submit and paste via `Enter` on the final single-line field or `Ctrl + Enter` from any field, and expand a collapsible native plain-text Live Preview that updates in real time as they type.

#### Scenario: Ctrl+Enter submits from any field including multi-line inputs
- **WHEN** the user is typing in a multi-line variable field and presses `Ctrl + Enter`
- **THEN** SmartClipboard validates inputs, resolves the template (respecting plain-text force if `Shift + Enter` initiated the flow), and pastes into the foreground target app

#### Scenario: Expanding Live Preview updates in real time
- **WHEN** the user expands the Live Preview section and types `SR-4201` into `{{$SR Number}}`
- **THEN** the preview immediately displays the substituted plain text with `SR-4201` highlighted
