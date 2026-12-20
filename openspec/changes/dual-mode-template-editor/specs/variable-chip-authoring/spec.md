# Spec Delta

## Purpose

Defines atomic inline Variable Chip and System Macro authoring inside the Template Editor, including keyboard insertion and click-to-configure variable metadata.

## ADDED Requirements

### Requirement: Accent Insert Variable action and atomic inline chips
The Template Editor toolbar SHALL include an accent-styled **Insert Variable** action (`Ctrl + Shift + X`) that wraps selected text (or prompts for a name at the cursor) into an atomic inline **Variable Chip** (`{{$Name}}`) in Rich Text mode—or inserts `{{$Name}}` in Plain Text mode—and also allows inserting System Macros (`{{@date}}`, `{{@time}}`, `{{@clipboard}}`).

#### Scenario: Highlighting placeholder text converts it into an atomic Variable Chip
- **WHEN** the user highlights `SR Number` in Rich Text mode and presses `Ctrl + Shift + X`
- **THEN** the selection becomes a single highlighted inline Variable Chip representing `{{$SR Number}}` that cannot be partially broken by a single backspace inside its label

#### Scenario: Typing {{$Name}} in Plain Text mode inserts variable cleanly
- **WHEN** the user presses `Ctrl + Shift + X` with `Customer` highlighted in Plain Text mode
- **THEN** the selection is replaced with `{{$Customer}}`

### Requirement: Click-to-configure Variable Chip Flyout
Clicking a Variable Chip in the editor SHALL open a lightweight configuration flyout allowing the user to edit its **Label**, **Default Value**, **Field Type** (`Single-line`, `Multi-line`, `Dropdown Choice` with choices list), and optional **Required** toggle, applying changes across all linked occurrences of that variable name.

#### Scenario: Configuring a Dropdown Choice variable updates all linked chips
- **WHEN** a template uses `{{$Timezone}}` twice, the user clicks the first chip, changes Field Type to **Dropdown Choice** (`EST`, `CST`, `PST`) with default `EST`, and closes the flyout
- **THEN** both occurrences share the updated `Timezone` metadata when saved and prompted in the Fill Variables View
