---
status: accepted
---

# Dual-Mode Template Editor (WebView2 + TipTap) with Pure-Native Picker

The Template Editor uses a bundled offline **WebView2** instance hosting **TipTap / ProseMirror** (controlled by a native WinUI 3 `CommandBar`) for Rich Text templates and a native WinUI 3 monospace `TextBox` for Plain Text templates, kept to a single reusable window. The Template Picker flyout and its Fill Variables View remain 100% native WinUI 3 with no WebView2 dependency.

## Considered Options

- **Native WinUI `RichEditBox`**: Zero WebView2 overhead, but speaks RTF natively and cannot reliably round-trip `CF_HTML` email signatures, tables, hyperlinks, and inline images into Outlook, Teams, or browsers.
- **WebView2 with raw `contenteditable`**: Preserves arbitrary Outlook/Word HTML verbatim, but lacks atomic inline nodes, making Variable Chips fragile to cursor/backspace edits and exposing `execCommand` quirks.
- **Multiple simultaneous Editor windows**: Allows side-by-side editing, but spawns multiple WebView2 browser processes and raises background memory footprint.

## Consequences

- Keeping WebView2 completely out of the Template Picker preserves the `< 150 ms` hotkey-to-focus latency KPI; the Fill Variables live preview renders natively as styled plain text.
- TipTap's strict ProseMirror schema guarantees atomic Variable Chips, but requires explicit schema support for tables and inline styles plus an "Edit HTML Source" overflow toggle for edge-case Outlook/Word markup.
- Because the app runs elevated, WebView2 must run with a strict Content Security Policy, `AreHostObjectsAllowed = false`, an explicit `%LocalAppData%\SmartClipboard\WebView2` user data folder, and sanitized HTML inputs (`HtmlSanitizer`).
