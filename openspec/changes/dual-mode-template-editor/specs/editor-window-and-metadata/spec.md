# Spec Delta

## Purpose

Defines the Template Editor's single reusable Mica window lifecycle, metadata controls, Light Mode preview toggle, unsaved-changes guard, and Save/Copy/Cancel footer workflow.

## ADDED Requirements

### Requirement: Single reusable Mica Editor with unsaved-changes protection
The Template Editor SHALL run as a single reusable resizable Mica window that prompts with an unsaved-changes confirmation dialog whenever the user attempts to close it or open a different template while edits are dirty.

#### Scenario: Switching templates with unsaved edits prompts before discarding
- **WHEN** the user edits Template A without saving and triggers Edit on Template B from the Template Picker
- **THEN** the existing Template Editor window comes to the foreground and prompts to **Save**, **Discard**, or **Cancel** before loading Template B

### Requirement: Template metadata bar
The Template Editor header SHALL provide inputs for **Template Title**, **Tags**, **Paste Mode** (`Rich Text / HTML` vs. `Plain Text / Code`), and a per-template **Enable Variables** toggle; saving with an empty title SHALL auto-populate a concise title from the first line of the body.

#### Scenario: Saving an untitled template auto-generates a title
- **WHEN** the user writes `Hi {{$Name}}, thanks for reaching out...` with an empty title field and clicks **Save Template**
- **THEN** the template saves with an auto-generated title derived from the first ~40 characters of the body

### Requirement: Preview in Light Mode toggle
When the operating system is in Dark Mode and the template is in Rich Text mode, the Template Editor SHALL provide a **Preview in Light Mode** toggle that renders the editing canvas on a light surface without changing the surrounding window theme.

#### Scenario: Authoring a light-background email in Dark Mode
- **WHEN** Windows is in Dark Mode and the user toggles **Preview in Light Mode** on
- **THEN** the rich-text canvas switches to a white/light email preview background with dark default text while the Mica window chrome and toolbar remain in Dark Mode

### Requirement: Fluent Editor footer actions
The Template Editor footer SHALL provide primary **`Save Template`** (`Ctrl + S`), secondary **`Copy to Clipboard`** (copies the current draft directly without modifying saved templates), and tertiary **`Cancel`** (`Esc`), without overwriting the clipboard during normal save operations.

#### Scenario: Saving persists without disturbing the user's clipboard
- **WHEN** the user edits a template and presses `Ctrl + S`
- **THEN** the template persists directly to storage and the user's existing Windows clipboard contents remain untouched

#### Scenario: Copy to Clipboard copies draft without saving
- **WHEN** the user modifies a template and clicks **Copy to Clipboard**
- **THEN** the current draft is placed on the Windows clipboard (HTML + plain-text fallback in Rich mode, plain text in Plain mode) without overwriting the saved template record
