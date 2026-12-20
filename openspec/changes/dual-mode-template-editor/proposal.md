# Proposal

## Why

The legacy WPF `WebEditor` pairs a dark title bar with a light-gray Win32 toolbar and an IE `mshtml` white canvas, exposes opaque HTML font-size indices (`1`–`7`), saves templates by hijacking the system clipboard via `SelectAll` + `Copy`, stores local `C:\...` image paths, has an unwired title box, shows a confusing `"Copy but Don't Save"` button, and injects raw `[-->x<--]` delimiters that are easy to corrupt while editing. SmartClipboard needs a cohesive, theme-aware Mica **Template Editor** that delivers full Outlook/Teams rich-HTML fidelity alongside a clean monospace Plain Text / Code mode and atomic visual Variable Chips.

## What Changes

- Build a single reusable resizable Mica **Template Editor** window (`MicaBackdrop`, custom `AppTitleBar`) with an unsaved-changes `ContentDialog` guard when closing or opening another template, keeping WebView2 memory low.
- Add a clean **Template Metadata Bar** for **Title** (auto-populated if blank on save), **Tags** (`TokenizingTextBox`), **Paste Mode** (`Rich Text / HTML` vs. `Plain Text / Code`), and a per-template **Enable Variables** toggle.
- Implement a **Dual-Mode Editing Surface**:
  - **Rich Text / HTML Mode:** Bundled offline **WebView2** hosting **TipTap / ProseMirror** (with tables, inline styles, hyperlinks, lists, base64 inline images, and atomic Variable Chip nodes), locked down with a strict CSP and `AreHostObjectsAllowed = false`, plus a **"Preview in Light Mode"** switch and an overflow **"Edit HTML Source"** toggle.
  - **Plain Text / Code Mode:** Native WinUI 3 monospace `TextBox`.
- Replace the two-row Win32 toolbar with a single native WinUI 3 `CommandBar` bridging to WebView2 (`Paragraph/Heading`, Font Family, real point sizes `8pt`–`72pt`, `B / I / U`, Text & Highlight Colors, Bullet/Numbered Lists, Hyperlink, Inline Image embedded as base64 `data:` URI, and accent **`Insert Variable`** at `Ctrl + Shift + X`; overflow holds alignment, indentation, clear formatting, and **Edit HTML Source**).
- Add atomic **Variable Chips** inside the editor with a click-to-open configuration `Flyout` (Label, Default Value, Field Type `Single-line` / `Multi-line` / `Dropdown Choice`, Choices, and optional `Required` toggle), plus System Macro insertion (`{{@date}}`, `{{@time}}`, `{{@clipboard}}`).
- Replace legacy top action buttons with a bottom-right Fluent footer: primary **`Save Template`** (`Ctrl + S`), secondary **`Copy to Clipboard`** (copies current draft without saving), and tertiary **`Cancel`** (`Esc`).

## Capabilities

### New Capabilities
- `editor-window-and-metadata`: Single reusable Mica Template Editor window, metadata bar, Light Mode preview toggle, footer actions, and unsaved-changes protection
- `rich-html-tiptap-editor`: Dual-mode Rich HTML (offline WebView2 + TipTap with native Fluent toolbar and Edit HTML Source) and Plain Text monospace editing surfaces
- `variable-chip-authoring`: Atomic inline Variable Chip and System Macro authoring (`Ctrl + Shift + X`) with lightweight click-to-configure Flyout

### Modified Capabilities
<!-- None -->

## Impact

- **UI Project (`SmartClipboard.WinUI`):** `TemplateEditorWindow`, `TemplateEditorViewModel`, `VariableChipFlyout`, `InsertLinkDialog`, native-to-WebView2 JSON message bridge.
- **Bundled Offline Web Assets (`SmartClipboard.WinUI/Assets/Editor/`):** Self-contained offline TipTap/ProseMirror JS/CSS bundle (zero external CDN requests, strict CSP, Fluent CSS theme variables).
- **Dependencies:** `Microsoft.Web.WebView2`, `CommunityToolkit.WinUI.Controls` (`TokenizingTextBox`), consumes `template-repository`, `html-sanitization`, and `variable-engine`.
- **References:** [GLOSSARY.md](../../../GLOSSARY.md), [ADR-0002](../../../docs/adr/0002-dual-mode-editor-webview2-tiptap-and-native-picker.md), [ADR-0003](../../../docs/adr/0003-sqlite-storage-with-inline-base64-images.md), [ADR-0004](../../../docs/adr/0004-collision-resistant-variable-syntax.md).
