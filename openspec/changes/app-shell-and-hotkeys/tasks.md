# Tasks

## 1. Solution Scaffolding & Project Setup

- [x] 1.1 Create `SmartClipboard.Core` (`net8.0`), `SmartClipboard.Core.Tests` (`net8.0`, xUnit), and `SmartClipboard.WinUI` (`net8.0-windows10.0.19041.0`, `WindowsPackageType=None`, `UseWinUI=true`) alongside `EnhancedClipboardWPF` and add them to the solution; verify `dotnet build SmartClipboard.Core.Tests` succeeds.
- [ ] 1.2 Add NuGet packages (`Microsoft.WindowsAppSDK`, `CommunityToolkit.Mvvm`, `CommunityToolkit.WinUI.Controls`, `WinUIEx`, `H.NotifyIcon.WinUI`, `Microsoft.Extensions.DependencyInjection`) and `app.manifest` with `requireAdministrator` and PerMonitorV2 DPI awareness; verify `SmartClipboard.WinUI` restores and builds cleanly on Windows.

## 2. Settings Store & Models (`SmartClipboard.Core`)

- [x] 2.1 Implement `AppSettings` model (hotkeys defaulting to `Win + Alt + V` and `Win + Alt + C`, startup flag, positioning mode, clipboard preservation toggle + 450 ms default delay) and `SettingsStore` atomic JSON read/write to `%LocalAppData%\SmartClipboard\settings.json` with corrupt-file backup and default fallback; verify xUnit tests pass for load, save, atomic replace, and corrupt JSON recovery.
- [x] 2.2 Implement hotkey combination validation in `SmartClipboard.Core` (requiring at least one modifier + virtual key and rejecting identical Invoke/Capture bindings); verify xUnit tests cover valid bindings, modifier-less rejections, and duplicate binding rejections.

## 3. Elevated Single-Instance Tray Lifecycle & Startup Registration

- [ ] 3.1 Configure DI bootstrap in `App.xaml.cs` with single-instance detection (`AppInstance` / named mutex + activation signal) so launching a second instance exits cleanly and activates the running instance; verify launching the executable twice produces one process and signals the first instance.
- [ ] 3.2 Add `H.NotifyIcon.WinUI` system tray icon starting minimized with no taskbar window, wired to left-click Picker toggle and right-click menu (**New Template**, **Settings**, **Exit** with full hotkey/tray cleanup); verify tray interactions and clean process termination on **Exit**.
- [ ] 3.3 Implement `StartupTaskService` using Windows Task Scheduler (per-user logon trigger with highest privileges) with error handling when policy blocks creation; verify toggling startup creates and deletes the scheduled task cleanly and reverts UI state on failure.

## 4. Global Hotkeys & Custom Acrylic Floating Toasts

- [ ] 4.1 Implement `GlobalHotkeyService` over a hidden Win32 `HWND_MESSAGE` window using `RegisterHotKey` (`MOD_NOREPEAT`) / `UnregisterHotKey`, returning structured `Success` / `Conflict` / `Invalid` results and supporting live rebinding; verify default hotkeys fire events and intentionally conflicting hotkeys return `Conflict` without crashing.
- [ ] 4.2 Implement `FloatingToastWindow` and `FloatingToastService` using `WindowEx` with `DesktopAcrylicBackdrop`, `WS_EX_NOACTIVATE | WS_EX_TOPMOST | WS_EX_TOOLWINDOW`, active-monitor bottom-right positioning, ~4 s auto-dismiss with pointer-hover pause, and clickable action buttons (**Edit**, **Undo**, **Open Settings**); verify triggering a toast while typing in Notepad never steals focus and action buttons execute and dismiss.

## 5. Mica Settings Window & System Theme Sync

- [ ] 5.1 Implement single-instance `SettingsWindow` (`MicaBackdrop`, custom `AppTitleBar`, `ThemeResource` tokens only) using `SettingsCard` sections for General/Startup, Hotkeys (live key-capture control), Picker Positioning, Clipboard Preservation, and Data/Migration placeholders; verify reopening Settings focuses the existing window and changes persist across restarts.
- [ ] 5.2 Wire startup hotkey conflict handling to show a floating toast with an **Open Settings** action and verify all shell windows (Settings and Floating Toast) dynamically follow Windows Light, Dark, and High Contrast theme changes.
