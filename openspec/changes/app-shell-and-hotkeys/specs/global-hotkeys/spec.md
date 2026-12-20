# Spec Delta

## Purpose

Manages system-wide keyboard shortcuts for invoking the Template Picker and triggering Quick-Capture, including international-safe defaults, user customization, and non-crashing conflict handling.

## ADDED Requirements

### Requirement: Collision-resistant default global hotkeys
The application SHALL register `Win + Alt + V` (Invoke Template Picker) and `Win + Alt + C` (Quick-Capture) as its default global shortcuts on first launch, avoiding `AltGr`, Windows OS, browser, and PowerToys shortcut collisions.

#### Scenario: Default hotkeys active on fresh install
- **WHEN** SmartClipboard starts with no prior user hotkey configuration
- **THEN** pressing `Win + Alt + V` invokes the Template Picker and pressing `Win + Alt + C` triggers Quick-Capture from any foreground application

### Requirement: Live hotkey customization and persistence
The application SHALL allow users to customize both global hotkeys in Settings, persisting valid combinations and re-registering them immediately without requiring a restart.

#### Scenario: User rebinds Invoke Picker hotkey
- **WHEN** the user assigns a valid new modifier+key combination for Invoke Template Picker in Settings
- **THEN** the previous hotkey is unregistered, the new hotkey is registered immediately, and the preference is persisted across restarts

#### Scenario: User attempts to bind identical shortcut to both actions
- **WHEN** the user enters the same shortcut already assigned to the other SmartClipboard action
- **THEN** the system rejects the duplicate binding and prompts the user to choose a distinct combination

### Requirement: Non-crashing hotkey conflict reporting
If a configured global hotkey is already claimed by another application or the operating system, SmartClipboard SHALL continue running normally and notify the user with a direct path to rebind the shortcut.

#### Scenario: Hotkey already registered by another app at startup
- **WHEN** SmartClipboard starts and another process already owns `Win + Alt + V`
- **THEN** SmartClipboard does not crash, registers all non-conflicting hotkeys, displays a conflict alert naming the blocked shortcut, and provides a direct action to open Hotkey Settings
