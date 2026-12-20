# Spec Delta

## Purpose

Defines the Template Picker flyout's frameless Acrylic window shell, `< 150 ms` launch responsiveness, caret-to-cursor spatial positioning, drag-and-pin behavior, and dismissal rules.

## ADDED Requirements

### Requirement: Frameless Acrylic flyout with sub-150 ms invoke focus
The Template Picker SHALL render as a frameless, rounded-corner Acrylic flyout using system theme tokens and no embedded web runtime, reaching interactive focus in under 150 ms when invoked via hotkey.

#### Scenario: Hotkey opens Picker ready for immediate typing
- **WHEN** the user presses the Invoke Template Picker hotkey (`Win + Alt + V`)
- **THEN** the Acrylic Template Picker appears in under 150 ms with keyboard focus already placed in the search input

### Requirement: Caret-to-cursor spatial positioning with monitor clamping
When unpinned, the Template Picker SHALL position itself near the active text caret, falling back to the mouse cursor when caret coordinates are unavailable, and SHALL clamp its bounds inside the active monitor's work area (honoring Settings overrides for always-cursor or active-monitor-center positioning).

#### Scenario: Caret unavailable in Chromium/Electron app falls back to cursor
- **WHEN** the user invokes the Template Picker from an application that does not expose UI Automation caret bounds
- **THEN** the flyout spawns near the current mouse cursor and shifts inward if necessary so no edge is clipped off the active monitor

#### Scenario: User overrides anchor mode in Settings
- **WHEN** Settings is configured to **Always at active monitor center**
- **THEN** invoking the unpinned Template Picker centers the flyout on the monitor containing the active foreground window

### Requirement: Top drag handle, Pin Flyout persistence, and dismiss behavior
The Template Picker SHALL provide a subtle top drag region and a footer **Pin Flyout** toggle; when unpinned, pressing `Esc`, pasting, or clicking outside dismisses the flyout, whereas when pinned, it remains open after pasting and remembers its last dragged screen position across invokes.

#### Scenario: Unpinned flyout dismisses on outside click or Escape
- **WHEN** the Template Picker is unpinned and the user clicks outside it or presses `Esc`
- **THEN** the flyout hides immediately without losing the foreground application's state

#### Scenario: Pinned flyout stays open and remembers dragged position
- **WHEN** the user toggles **Pin Flyout** on, drags the flyout to a secondary corner, and pastes a template
- **THEN** the flyout stays visible for rapid multi-pasting and reopens at that dragged position until unpinned
