---
status: accepted
---

# Unpackaged, Elevated WinUI 3 App with Shared Core Library

We will build SmartClipboard as a standalone, unpackaged `.NET 8` WinUI 3 app (`SmartClipboard.WinUI`) backed by a platform-agnostic `.NET 8` library (`SmartClipboard.Core`) alongside the existing `EnhancedClipboardWPF` project, and run it elevated (UAC / Task Scheduler with highest privileges at login).

## Considered Options

- **MSIX-packaged, non-elevated WinUI 3 app**: Store-ready with built-in `StartupTask` and packaged notification identity, but Windows UIPI silently drops `SendInput` (`Ctrl + V` / `Ctrl + C`) when targeting elevated windows like Administrator PowerShell or Terminal, and MSIX virtualizes `%LocalAppData%`.
- **PowerToys module**: Aligns with upstream PowerToys, but imposes PowerToys' module host, IPC, settings schema, and naming collision with PowerToys' existing *Advanced Paste* utility.
- **In-place WPF replacement**: Loses the existing WPF prototype as a side-by-side reference and blurs legacy vs. new code.

## Consequences

- `SendInput` auto-paste and Quick-Capture work reliably across both normal and Administrator windows.
- Pure domain logic (variable parser/substitutor, SQLite repository, HTML sanitizer, legacy migrator) lives in `SmartClipboard.Core` and can be unit-tested independently of WinUI 3.
- Startup registration uses Task Scheduler (highest privileges) instead of MSIX `StartupTask` or the Run registry key.
- Running elevated increases the security sensitivity of embedded web content (requiring strict HTML sanitization and WebView2 CSP) and causes Windows UIPI to block drag-and-drop from non-elevated Explorer windows into the editor.
