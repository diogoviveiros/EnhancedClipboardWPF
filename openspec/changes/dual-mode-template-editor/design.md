# Design

## Context

See `proposal.md` for motivation. Per [ADR-0002](../../../docs/adr/0002-dual-mode-editor-webview2-tiptap-and-native-picker.md), SmartClipboard isolates WebView2 strictly inside one reusable `TemplateEditorWindow` hosting a bundled offline TipTap / ProseMirror editor bridged to a native WinUI 3 `CommandBar`. Per [ADR-0001](../../../docs/adr/0001-unpackaged-elevated-winui3-with-shared-core.md), because the process runs elevated, WebView2 security hardening is mandatory.

## Goals / Non-Goals

**Goals:**
- Provide 100% offline TipTap / ProseMirror rich editing with custom atomic `VariableChip` and `SystemMacroChip` inline nodes.
- Keep all toolbar chrome, color pickers, variable config flyouts, and metadata inputs in native WinUI 3 XAML for true Fluent Design 2 and Mica cohesion.
- Never touch the user's system clipboard during Save (fixing the legacy WPF `SelectAll` + `Copy` hack).

**Non-Goals:**
- Multiple simultaneous Editor windows (single reusable instance keeps memory low).
- Drag-and-drop image files from unelevated Windows Explorer (blocked by UIPI when elevated; supported via native File Picker button and `Ctrl + V` image paste instead).

## Decisions

### 1. Native-to-WebView2 Message Bridge (`PostWebMessageAsJson`)
- **Choice:** Host the bundled offline editor assets (`index.html`, `editor.bundle.js`, `editor.css`) from `SmartClipboard.WinUI/Assets/Editor/` via `CoreWebView2.SetVirtualHostNameToFolderMapping("editor.smartclipboard.local", ..., CoreWebView2HostResourceAccessKind.DenyCors)`.
- **Security Hardening:**
  - Dedicated user data folder: `%LocalAppData%\SmartClipboard\WebView2`.
  - Strict CSP in `index.html`: `default-src 'none'; script-src https://editor.smartclipboard.local; style-src https://editor.smartclipboard.local 'unsafe-inline'; img-src data: https:;`.
  - Disable `AreHostObjectsAllowed`, `AreDefaultContextMenusEnabled` (or custom menu), `IsScriptEnabled = true` (local bundle only), and cancel all external navigations (`NavigationStarting` blocks anything outside `editor.smartclipboard.local`, opening external clicked links via `Launcher` only on `Ctrl + Click`).
- **Protocol:**
  - **Host → WebView2:** `loadDocument`, `execCommand` (`bold`, `italic`, `fontSize`, `foreColor`, `insertLink`, `insertImageBase64`, `insertVariableChip`, `insertMacroChip`, `setTheme`), `requestSnapshot`.
  - **WebView2 → Host:** `ready`, `selectionStateChanged` (syncs active `CommandBar` toggle states, font family, font size), `contentChanged` (marks dirty), `chipClicked` (sends variable name + bounding rect so WinUI anchors the native `VariableChipFlyout` right next to the chip!).

### 2. Custom TipTap Atomic Inline Nodes
- **Choice:** Define two `atom: true, inline: true` TipTap nodes:
  - `variableChip`: renders as a Fluent-styled pill (`{{$Name}}`), serializes to `<span data-sc-var="Name">{{$Name}}</span>`.
  - `systemMacroChip`: renders with a subtle icon/muted accent pill (`{{@date}}`, `{{@time}}`, `{{@clipboard}}`), serializes to `<span data-sc-macro="date" data-sc-format="...">{{@date:...}}</span>`.
- **Schema Extensions:** Include `@tiptap/starter-kit`, `@tiptap/extension-underline`, `@tiptap/extension-text-style`, `@tiptap/extension-color`, `@tiptap/extension-highlight`, `@tiptap/extension-font-family`, custom `FontSize` mark (`8pt`–`72pt`), `@tiptap/extension-link`, `@tiptap/extension-image` (`allowBase64: true`), `@tiptap/extension-table` (+ Row/Header/Cell), and `@tiptap/extension-text-align`.

### 3. Inline Image Handling on Insert & Paste
- **Choice:** When the user clicks **Insert Image** (WinUI file picker) or pastes an image inside WebView2, read the raster bytes (`png`/`jpeg`/`gif`/`webp`), encode as `data:image/<type>;base64,...`, and insert into TipTap. Warn gently if a single pasted image exceeds 2 MB so users notice before bloating their template.

### 4. Edit HTML Source & Plain Text Mode Switching
- **Choice:** Toggling **Edit HTML Source** requests current HTML from WebView2 and displays a native monospace `TextBox`; toggling back passes the edited HTML through `HtmlSanitizationService` before reloading TipTap.
- Switching **Paste Mode** to `Plain Text / Code` extracts plain text into the native monospace `TextBox` and hides WebView2 + rich formatting controls (retaining the prior `htmlBody` in memory during the current edit session until Save in case the user toggles back accidentally).

## Risks / Trade-offs

- **ProseMirror schema normalizing exotic Outlook `<div>`/inline CSS** → Mitigated by supporting tables + inline text styles and providing the **Edit HTML Source** overflow toggle for manual adjustments.
- **WebView2 cold-init taking ~300–500 ms on first Editor open** → Acceptable because Editor is a secondary authoring window, not the `< 150 ms` Template Picker; show a subtle `ProgressRing` until WebView2 posts `ready`, and keep the hidden Editor window warm after first use (or hide on close) for instant subsequent edits.
- **Frontend asset bundling toolchain** → Pre-build the small offline TipTap bundle with esbuild/Vite under `SmartClipboard.EditorWeb/` outputting into `SmartClipboard.WinUI/Assets/Editor/` so Windows MSBuild has zero Node runtime requirement at app runtime.
