# Spec Delta

## Purpose

Defines the Template Picker's search, tag filtering, Fluent card layout, pinned ordering, drag/keyboard reordering, card actions, and keyboard-first paste accelerators.

## ADDED Requirements

### Requirement: Instant fuzzy search and single-select tag filtering
The Template Picker SHALL filter cards in real time as the user types in the auto-focused search box (matching titles, tags, and plain-text previews) combined with a single-row scrollable single-select tag bar (`All` plus each user tag).

#### Scenario: Typing filters cards across titles, tags, and previews
- **WHEN** the user opens the Template Picker and types `init`
- **THEN** cards matching `init` in their title, tags, or preview remain visible and the top matching card is pre-selected for immediate `Enter` activation

#### Scenario: Selecting a tag narrows visible cards
- **WHEN** the user selects the `Support` tag in the tag bar
- **THEN** only templates tagged `Support` are displayed until another tag or `All` is selected

### Requirement: Fluent card presentation with hover/focus actions
Each template card SHALL display a 1-line bold title, an accent variable-count badge when user variables exist, a Paste Mode icon (Rich Text vs. Plain Text), a 2-line ellipsis-trimmed preview, and hover/focus-revealed actions (`Pin`, `Edit`, and `More (...)` containing `Duplicate` and Undo-backed `Delete`).

#### Scenario: Resting card remains uncluttered and trims long previews
- **WHEN** a template has a multi-paragraph body and the card is neither hovered nor focused
- **THEN** the preview trims cleanly to two lines with an ellipsis and secondary action buttons remain hidden until hover or keyboard focus

#### Scenario: Deleting a card triggers an Undo floating toast
- **WHEN** the user selects **Delete** from a card's `More (...)` menu
- **THEN** the card disappears immediately from the list and a floating toast offers an **Undo** action to restore it

### Requirement: Pinned-top ordering with drag and keyboard reordering
Pinned Templates SHALL always render in a top section above unpinned templates, and users SHALL be able to reorder cards within their section via pointer drag-and-drop or `Alt + ↑` / `Alt + ↓`.

#### Scenario: Keyboard reordering persists updated sort order
- **WHEN** the user focuses a card and presses `Alt + ↑`
- **THEN** the card swaps upward within its section (pinned or unpinned) and its updated order persists across restarts

### Requirement: Keyboard-first paste and edit accelerators
The Template Picker SHALL support `↑`/`↓` navigation, `Enter` to paste (or open Fill Variables View if user variables exist), `Shift + Enter` to force plain-text paste, `Ctrl + 1` through `Ctrl + 9` to activate the currently visible top 9 cards (showing `1–9` keycap hints while `Ctrl` is held), and `Ctrl + E` to edit the selected card.

#### Scenario: Ctrl+1..9 activates the visible filtered top 9 slots
- **WHEN** the user filters the list to three matching templates and presses `Ctrl + 2`
- **THEN** the second currently visible matching template is activated immediately

#### Scenario: Shift+Enter forces plain-text paste for a Rich Text template
- **WHEN** the user highlights a Rich Text template with no user variables and presses `Shift + Enter`
- **THEN** the template is pasted strictly as plain text without HTML formatting

### Requirement: Utility footer bar
The Template Picker footer SHALL provide quick actions for **`+ New Template`**, **`Pin Flyout`**, and **`Settings`**.

#### Scenario: Clicking New Template opens the Template Editor
- **WHEN** the user clicks **`+ New Template`** in the footer
- **THEN** the Template Editor opens with a blank unsaved template draft
