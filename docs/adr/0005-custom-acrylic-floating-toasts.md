---
status: accepted
---

# Custom Acrylic Floating Toasts Instead of Windows App Notifications

Feedback toasts (Quick-Capture confirmation with Edit/Undo, Delete Undo, and hotkey conflict alerts) are rendered using a custom lightweight, non-focus-stealing WinUI 3 Acrylic floating window (`WS_EX_NOACTIVATE`) anchored to the bottom-right of the active monitor, rather than Windows App SDK's `AppNotificationManager`.

## Considered Options

- **Windows App SDK `AppNotificationManager`**: Native Action Center integration, but unpackaged WinUI 3 apps running elevated suffer COM registration and activation failures under Administrator tokens, and native toasts are silently hidden when Windows Focus Assist / Do Not Disturb is active.
- **Tray balloon notifications (`Shell_NotifyIcon`)**: Works without COM activation, but lacks Fluent styling and reliable inline action buttons ("Edit" / "Undo").

## Consequences

- Capture and Undo feedback works reliably under Administrator elevation without stealing keyboard focus from the user's active app.
- Toasts remain visible during Focus Assist and auto-dismiss after ~4 seconds without cluttering Windows Action Center history.
