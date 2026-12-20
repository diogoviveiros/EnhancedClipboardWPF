# Spec Delta

## Purpose

Defines SmartClipboard's unpackaged, elevated Windows 11 background application lifecycle, single-instance enforcement, system tray controls, and login startup registration.

## ADDED Requirements

### Requirement: Single-instance elevated startup to system tray
The application SHALL run elevated as an unpackaged Windows desktop utility and enforce a single running instance per user session, starting minimized to the system tray without opening a taskbar window.

#### Scenario: First launch starts minimized to tray
- **WHEN** the user launches SmartClipboard with no other instance running
- **THEN** the process starts with elevated privileges and places an icon in the Windows system tray without displaying a taskbar button or stealing foreground focus

#### Scenario: Second launch signals existing instance
- **WHEN** the user launches SmartClipboard while an instance is already running
- **THEN** the second process exits without duplicating the tray icon and activates the existing instance's Template Picker

### Requirement: System tray interactions
The system tray icon SHALL provide immediate access to SmartClipboard's primary surfaces and clean application exit.

#### Scenario: Left-click tray icon toggles Template Picker
- **WHEN** the user left-clicks the SmartClipboard system tray icon
- **THEN** the Template Picker opens (or hides if already visible)

#### Scenario: Right-click tray icon shows context menu
- **WHEN** the user right-clicks the SmartClipboard system tray icon
- **THEN** a context menu is shown with actions for **New Template**, **Settings**, and **Exit**

#### Scenario: Exit cleanly releases OS resources
- **WHEN** the user selects **Exit** from the tray context menu
- **THEN** the application unregisters all global hotkeys, removes the tray icon, closes all windows, and terminates cleanly

### Requirement: Optional login startup with highest privileges
The application SHALL allow users to enable or disable automatic launch at Windows sign-in without triggering a UAC prompt on login.

#### Scenario: User enables Run at Windows startup
- **WHEN** the user enables **Run at Windows startup** in Settings
- **THEN** SmartClipboard registers a per-user login startup entry configured to run with highest privileges

#### Scenario: User disables Run at Windows startup
- **WHEN** the user disables **Run at Windows startup** in Settings
- **THEN** SmartClipboard removes the login startup entry so the application does not launch automatically on next sign-in

### Requirement: System theme synchronization
All application windows SHALL synchronize automatically with the active Windows theme (Light, Dark, and High Contrast) with no hardcoded color overrides.

#### Scenario: Windows switches from Dark to Light theme while running
- **WHEN** the operating system theme changes while SmartClipboard is running
- **THEN** the Template Picker, Template Editor, Settings window, and floating toasts update their surface materials, foreground, and accent tokens immediately
