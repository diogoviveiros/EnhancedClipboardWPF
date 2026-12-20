# Spec Delta

## Purpose

Provides lightweight, non-focus-stealing floating feedback notifications that work reliably under Administrator elevation and Focus Assist for Quick-Capture, Delete Undo, and hotkey conflict alerts.

## ADDED Requirements

### Requirement: Non-focus-stealing floating toast presentation
Feedback notifications SHALL appear as lightweight Acrylic floating overlays anchored near the bottom-right corner of the active monitor without stealing keyboard focus from the user's current application.

#### Scenario: Toast appears while user is typing
- **WHEN** SmartClipboard displays a confirmation or status toast while the user is typing in another application
- **THEN** the toast renders visibly above the work area on the active monitor while keyboard input continues flowing uninterrupted to the active application

### Requirement: Auto-dismiss and pointer-hover pause
Each floating toast SHALL automatically dismiss after approximately 4 seconds, pausing its dismissal countdown while the user hovers over it.

#### Scenario: Toast auto-dismisses when ignored
- **WHEN** a toast is shown and the user does not interact with it
- **THEN** the toast closes automatically after approximately 4 seconds without leaving an entry in Windows Action Center

#### Scenario: Hovering pauses dismissal
- **WHEN** the user moves the pointer over an active toast
- **THEN** the auto-dismiss timer pauses until the pointer leaves the toast

### Requirement: Interactive toast actions
Floating toasts SHALL support contextual action buttons (such as **Edit**, **Undo**, or **Open Settings**) that execute immediately when clicked and dismiss the toast.

#### Scenario: Clicking an action button executes and dismisses
- **WHEN** the user clicks an action button on a floating toast
- **THEN** the associated action runs immediately and the toast dismisses
