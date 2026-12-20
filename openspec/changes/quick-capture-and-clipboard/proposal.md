# Proposal

## Why

The legacy `EnhancedClipboardWPF` capture and paste pipeline uses blind `Thread.Sleep(500)` / `Thread.Sleep(600)` calls in `InputManager.cs` and `MainWindow.xaml.cs`, mislabels plain text as `RTF` and crashes when wrapping plain text with `ConvertHtmlToClipboardData`, fails to restore focus reliably when modifier keys are still held, leaves volatile Outlook `file:///.../Temp/` image references intact, and permanently overwrites the user's clipboard on every paste or capture. SmartClipboard needs a deterministic, non-destructive clipboard and input automation pipeline that works seamlessly across Outlook, Teams, Word, browsers, and Administrator terminals.

## What Changes

- Replace fixed-sleep Quick-Capture (`Win + Alt + C`) with modifier-release detection + `GetClipboardSequenceNumber()` polling (~400 ms timeout) around `SendInput(Ctrl + C)`, automatically converting volatile local/temp `file:///` images to base64 `data:` URIs, sanitizing captured HTML, saving with an auto-generated title (~40 chars), and displaying an **Edit / Undo** floating toast.
- Fall back gracefully when nothing is selected during Quick-Capture by saving the current clipboard text/HTML with a **"Saved from clipboard"** toast (and restoring the prior clipboard whenever selection capture ran).
- Implement reliable **Multi-Format Auto-Paste**: write properly framed `CF_HTML` (`HtmlFormatHelper.CreateHtmlFormat`) **and** plain-text fallback (`CF_UNICODETEXT`) for Rich Text templates (or plain text only for Plain Text mode / `Shift + Enter`), restore focus to the recorded foreground window (`SetForegroundWindow`), ensure physical modifier keys are released, and dispatch `SendInput(Ctrl + V)` (working into Administrator windows via elevated privilege).
- Implement **Clipboard Preservation** (enabled by default in Settings): snapshot common clipboard formats (Plain Text, HTML, RTF, Image, FileDrop) up to a ~10 MB cap before pasting or capturing and restore them after a configurable **450 ms** delay so slow Electron/Office paste consumers finish reading first.

## Capabilities

### New Capabilities
- `quick-capture-workflow`: Sequence-verified Quick-Capture from active selection with clipboard fallback, image inlining, HTML sanitization, and non-intrusive toast feedback
- `multi-format-auto-paste`: Focus-preserving multi-format (`CF_HTML` + plain text) and plain-text-only automated paste into standard and elevated target windows
- `clipboard-preservation`: Common-format clipboard snapshotting (up to ~10 MB) and configurable delayed restoration after paste or selection capture

### Modified Capabilities
<!-- None -->

## Impact

- **Core Library (`SmartClipboard.Core`):** `CfHtmlFormatter` (UTF-8 byte-accurate `CF_HTML` header builder/stripper), `CaptureClassificationService` (HTML vs. Plain Text detection + auto-title generation), and unit tests.
- **UI/Interop Layer (`SmartClipboard.WinUI`):** `QuickCaptureService`, `AutoPasteService`, `ClipboardSnapshotService`, `Win32InputService` (`SendInput`, `GetAsyncKeyState` modifier-release wait, `GetClipboardSequenceNumber`, `GetForegroundWindow` / `SetForegroundWindow`).
- **Dependencies:** Consumes `template-repository`, `html-sanitization`, `floating-toasts`, `settings-window`, and `variable-engine`.
- **References:** [GLOSSARY.md](../../../GLOSSARY.md), [ADR-0001](../../../docs/adr/0001-unpackaged-elevated-winui3-with-shared-core.md), [ADR-0003](../../../docs/adr/0003-sqlite-storage-with-inline-base64-images.md), [ADR-0005](../../../docs/adr/0005-custom-acrylic-floating-toasts.md).
