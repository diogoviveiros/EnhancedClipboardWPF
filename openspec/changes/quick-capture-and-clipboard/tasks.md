# Tasks

## 1. CF_HTML Formatter & Capture Classification (`SmartClipboard.Core`)

- [ ] 1.1 Implement `CfHtmlFormatter` (`WrapFragment` with UTF-8 byte-accurate Version 0.9 offsets and `ExtractFragment` handling `<!--StartFragment-->`..`<!--EndFragment-->`, `<body>`, and multi-byte Unicode characters) in `SmartClipboard.Core`; verify xUnit tests pass across ASCII, emoji/UTF-8, Outlook HTML fragments, and edge-case inputs without throwing on plain text.
- [ ] 1.2 Implement `CaptureClassificationService` in `SmartClipboard.Core` to classify captured payloads into `RichHtml` vs. `PlainText` and generate clean ~40-character titles from the first non-empty line; verify xUnit tests cover multiline text, whitespace-only leading lines, long first lines, and HTML-only vs. plain-text payloads.

## 2. Win32 Input Automation & Clipboard Snapshot Service (`SmartClipboard.WinUI`)

- [ ] 2.1 Implement `Win32InputService` providing modifier-release polling (`GetAsyncKeyState` up to 300 ms), `SendCopyAsync` (`Ctrl + C`), `SendPasteAsync` (`Ctrl + V`), `GetClipboardSequenceNumber`, and foreground focus restore (`SetForegroundWindow` with 100 ms `GetForegroundWindow` settle check); verify sending paste into Notepad and Administrator PowerShell injects text cleanly with zero stuck modifiers.
- [ ] 2.2 Implement `ClipboardSnapshotService` capturing `CF_UNICODETEXT`, `HTML Format`, `Rich Text Format`, bitmap/PNG image, and `CF_HDROP` up to a 10 MB total byte cap (with `OpenClipboard` retry backoff and non-history `ClipboardContentOptions`) plus cancellable delayed restore (default 450 ms, configurable via `AppSettings`) that preserves the original snapshot across rapid pinned multi-pastes; verify restoring text, HTML, image, and oversized (>10 MB skip) clipboard payloads works without crashing.

## 3. Quick-Capture & Multi-Format Auto-Paste Pipelines

- [ ] 3.1 Implement `QuickCaptureService` wired to the `Win + Alt + C` hotkey: snapshot prior clipboard, poll `GetClipboardSequenceNumber()` for up to 400 ms after `SendCopyAsync`, fall back to current clipboard with `"Saved from clipboard"` when unchanged, run `InlineImageInliner` + `HtmlSanitizationService`, persist via `SqliteTemplateRepository`, restore prior clipboard after selection capture, and show the Acrylic floating toast with **Edit** and **Undo** actions; verify capturing from Outlook (HTML + local temp image), VS Code (plain text), and empty-selection clipboard fallback all succeed.
- [ ] 3.2 Implement `AutoPasteService` invoked by `TemplatePickerWindow` / `FillVariablesPage`: snapshot prior clipboard (if enabled), write `CF_HTML` + plain-text fallback (or plain text only for `PlainText` / `Shift + Enter`) with `IsAllowedInHistory = false`, hide unpinned Picker, restore `targetHwnd`, dispatch `SendPasteAsync`, and schedule delayed clipboard restoration; verify pasting Rich Text into Outlook/Teams preserves links, lists, and base64 signatures, `Shift + Enter` pastes unformatted plain text, and the prior clipboard item returns after 450 ms.
