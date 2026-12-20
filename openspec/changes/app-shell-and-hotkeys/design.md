# Design

## Context

See `proposal.md` for motivation and scope. SmartClipboard is being built alongside `EnhancedClipboardWPF` as two `.NET 8` projects (`SmartClipboard.Core` and `SmartClipboard.WinUI`) targeting unpackaged Windows 11 deployment (`WindowsPackageType=None`) with Administrator elevation ([ADR-0001](../../../docs/adr/0001-unpackaged-elevated-winui3-with-shared-core.md), [ADR-0005](../../../docs/adr/0005-custom-acrylic-floating-toasts.md)).

## Goals / Non-Goals

**Goals:**
- Establish the solution layout (`SmartClipboard.Core` + `SmartClipboard.WinUI` + `SmartClipboard.Core.Tests`) with clean MVVM/DI separation.
- Deliver a reliable elevated single-instance background tray lifecycle with zero taskbar clutter.
- Provide conflict-tolerant Win32 global hotkey management with live rebinding.
- Provide an elevation-safe custom Acrylic floating toast service and single-instance Mica Settings window.

**Non-Goals:**
- Template Picker UI, Dual-Mode Editor UI, Variable Engine, SQLite repository, or Clipboard Capture/Paste pipelines (each owned by its own OpenSpec change).
- MSIX Store packaging, legacy File templates, or Copilot/AI transforms.

## Decisions

### 1. Side-by-side `.NET 8` Solution Architecture with DI
- **Choice:** Add `SmartClipboard.Core` (net8.0, no WinUI dependency), `SmartClipboard.Core.Tests` (xUnit), and `SmartClipboard.WinUI` (net8.0-windows10.0.19041.0, `WindowsPackageType=None`, `UseWinUI=true`) to the solution, wired via `Microsoft.Extensions.DependencyInjection` and `CommunityToolkit.Mvvm`.
- **Rationale:** Keeps all non-UI services (settings persistence, hotkey model validation, future variable/storage engines) cross-platform unit-testable while leaving `EnhancedClipboardWPF` intact as a reference.
- **Alternatives Considered:** Single monolithic WinUI project (blocks pure unit tests on non-Windows CI); replacing WPF in-place (loses reference build).

### 2. Single-Instance Enforcement & Elevation Manifest
- **Choice:** Configure `app.manifest` with `requestedExecutionLevel level="requireAdministrator"`. Enforce single-instance via `Microsoft.Windows.AppLifecycle.AppInstance.FindOrRegisterForKey("SmartClipboard.MainInstance")` (or a named `Mutex` + WM activation message for unpackaged reliability) so a second launch redirects to the running instance and toggles the Picker.
- **Startup Registration:** Use Windows Task Scheduler (per-user logon trigger, `RunLevel = Highest`) via `schtasks` / COM `TaskScheduler` so elevated login launch bypasses the UAC prompt.
- **Alternatives Considered:** Registry `HKCU\...\Run` (Windows blocks elevated executables at login); MSIX `StartupTask` (unavailable in unpackaged apps).

### 3. System Tray & Window Management
- **Choice:** Use `H.NotifyIcon.WinUI` (`TaskbarIcon`) owned by `App` and `WinUIEx` (`WindowEx`) for backdrop (`MicaBackdrop` / `DesktopAcrylicBackdrop`), DPI-aware positioning, and `OverlappedPresenter` configuration.
- **Rationale:** Matches proven WinUI 3 community patterns and avoids raw Win32 `Shell_NotifyIcon` boilerplate.

### 4. Global Hotkey Manager with Hidden Message-Only Window
- **Choice:** Implement `GlobalHotkeyService` over a hidden Win32 message-only window (`HWND_MESSAGE`) listening for `WM_HOTKEY`, replacing the legacy WinForms `NativeWindow` + throwing `HotKeyManager.cs`. Return structured `HotkeyRegistrationResult` (`Success` / `Conflict` / `Invalid`) instead of throwing.
- **Defaults:** `Win + Alt + V` (`MOD_WIN | MOD_ALT | MOD_NOREPEAT`, `VK_V`) and `Win + Alt + C` (`MOD_WIN | MOD_ALT | MOD_NOREPEAT`, `VK_C`). Using `MOD_NOREPEAT` prevents key-hold repeat floods.

### 5. Custom Acrylic Floating Toast Window (`WS_EX_NOACTIVATE`)
- **Choice:** Implement `FloatingToastService` backed by a reusable borderless `WindowEx` styled with `DesktopAcrylicBackdrop`, `WS_EX_NOACTIVATE | WS_EX_TOPMOST | WS_EX_TOOLWINDOW`, positioned at the bottom-right of the active monitor work area via `MonitorFromWindow` / `GetMonitorInfo`.
- **Rationale:** Avoids elevated unpackaged `AppNotificationManager` COM activation failures and Focus Assist suppression ([ADR-0005](../../../docs/adr/0005-custom-acrylic-floating-toasts.md)).

### 6. Settings Persistence (`%LocalAppData%\SmartClipboard\settings.json`)
- **Choice:** JSON record `AppSettings` in `SmartClipboard.Core` serialized atomically (write temp file + `File.Move(..., overwrite: true)`). Corrupt files are copied to `settings.json.corrupt.<timestamp>` before resetting to defaults.

## Risks / Trade-offs

- **Elevated process blocks Explorer drag-and-drop (UIPI)** → Accepted trade-off for Admin Terminal/PowerShell auto-paste; Editor image insertion uses file picker and clipboard paste rather than Explorer drag-drop.
- **Task Scheduler registration failure if policy restricts scheduled tasks** → Catch error gracefully in Settings UI, show explanatory inline error banner, and revert the startup toggle state.
- **WinUI 3 build requires Windows SDK** → Keep `SmartClipboard.Core` pure `net8.0` so core logic and tests remain verifiable even on Linux/CI, while `SmartClipboard.WinUI` builds on Windows.
