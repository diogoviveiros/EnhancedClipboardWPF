# Proposal

## Why

The legacy `EnhancedClipboardWPF` prototype launches hidden with no system tray icon, no single-instance lock, no Settings UI, and hardcoded `Ctrl + Alt + C/V` hotkeys that collide with `AltGr` on international keyboards and throw an unhandled exception when already registered. Porting SmartClipboard to WinUI 3 requires a modern unpackaged, elevated Windows 11 shell with reliable background lifecycle management, collision-free customizable hotkeys, and elevation-safe floating feedback notifications.

## What Changes

- Introduce side-by-side `.NET 8` projects (`SmartClipboard.Core` and `SmartClipboard.WinUI`) alongside `EnhancedClipboardWPF`, packaged as an unpackaged (`WindowsPackageType=None`) WinUI 3 app running elevated so automated paste works into Administrator windows.
- Add a single-instance background system tray lifecycle (`H.NotifyIcon.WinUI`) with left-click Picker toggle, right-click context menu (`New Template`, `Settings`, `Exit`), and optional Task Scheduler login startup with highest privileges.
- Replace hardcoded `Ctrl + Alt + C/V` hotkeys with customizable global hotkeys defaulting to `Win + Alt + V` (Invoke Template Picker) and `Win + Alt + C` (Quick-Capture), surfacing non-crashing conflict alerts instead of throwing exceptions.
- Add a custom lightweight Acrylic floating toast surface (`WS_EX_NOACTIVATE`) for non-focus-stealing feedback (Quick-Capture confirmation, Delete Undo, hotkey conflict alerts) that works reliably under Administrator elevation and Focus Assist.
- Add a single-instance Mica **Settings** window (`SettingsCard` layout) covering General/Startup, Hotkeys, Positioning, Clipboard Preservation, Import/Export, and Legacy Migration entry points.
- Exclude legacy File templates (`FileItems.json`) and Copilot/AI stubs (`Copilot.xaml`) from v1 scope.

## Capabilities

### New Capabilities
- `app-shell-lifecycle`: Unpackaged elevated WinUI 3 application shell, single-instance guard, system tray presence, and Task Scheduler startup registration
- `global-hotkeys`: System-wide hotkey registration, persistence, live rebinding, and graceful conflict reporting
- `floating-toasts`: Non-focus-stealing Acrylic floating notifications with auto-dismiss and interactive action buttons
- `settings-window`: Single-instance Mica Settings window and persisted user preferences store

### Modified Capabilities
<!-- None — this is the first OpenSpec change establishing SmartClipboard's foundational capabilities. -->

## Impact

- **New Projects:** `SmartClipboard.Core/SmartClipboard.Core.csproj` and `SmartClipboard.WinUI/SmartClipboard.WinUI.csproj` added to solution alongside `EnhancedClipboardWPF`.
- **Dependencies:** `Microsoft.WindowsAppSDK`, `CommunityToolkit.Mvvm`, `CommunityToolkit.WinUI.Controls`, `WinUIEx`, `H.NotifyIcon.WinUI`.
- **OS Integration:** Win32 `RegisterHotKey` / `UnregisterHotKey`, `WS_EX_NOACTIVATE`, Windows UAC manifest (`requireAdministrator`), and Windows Task Scheduler for login startup.
- **Persistence:** User settings stored at `%LocalAppData%\SmartClipboard\settings.json`.
- **References:** [GLOSSARY.md](../../../GLOSSARY.md), [ADR-0001](../../../docs/adr/0001-unpackaged-elevated-winui3-with-shared-core.md), [ADR-0005](../../../docs/adr/0005-custom-acrylic-floating-toasts.md), [ADR-0006](../../../docs/adr/0006-v1-scope-excludes-file-templates-and-ai.md).
