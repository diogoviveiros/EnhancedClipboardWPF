# Tasks

## 1. Bundled Offline TipTap Editor Web Assets (`SmartClipboard.EditorWeb`)

- [ ] 1.1 Scaffold offline TipTap/ProseMirror bundle (`SmartClipboard.EditorWeb` building to `SmartClipboard.WinUI/Assets/Editor/`) with strict CSP `index.html`, Fluent Light/Dark/High-Contrast CSS tokens, starter kit, underline, text-style, color, highlight, font-family, `8pt`–`72pt` `FontSize` mark, link, base64 image, table, and text-align extensions; verify offline bundle builds cleanly with zero external CDN URLs.
- [ ] 1.2 Implement custom atomic `variableChip` (`<span data-sc-var="...">`) and `systemMacroChip` (`<span data-sc-macro="...">`) TipTap nodes plus bidirectional JSON bridge (`loadDocument`, `execCommand`, `requestSnapshot`, `setTheme`, `selectionStateChanged`, `contentChanged`, `chipClicked`) and clipboard image paste-to-base64 conversion; verify unit/headless tests confirm atomic chip deletion, HTML round-trip serialization, and selection-state messages.

## 2. Single Reusable Mica Editor Window & Metadata Bar (`SmartClipboard.WinUI`)

- [ ] 2.1 Implement single-instance reusable `TemplateEditorWindow` (`MicaBackdrop`, custom `AppTitleBar`) and `TemplateEditorViewModel` with unsaved-changes `ContentDialog` guard on window close and template switching, plus metadata bar (**Title** with auto-generation if blank on save, **Tags** `TokenizingTextBox`, **Paste Mode** selector, **Enable Variables** toggle, and **Preview in Light Mode** switch); verify switching templates while dirty prompts **Save / Discard / Cancel** and saving an untitled draft auto-populates a title without touching the system clipboard.
- [ ] 2.2 Implement Fluent bottom-right footer (**`Save Template`** `Ctrl + S`, **`Copy to Clipboard`**, **`Cancel`** `Esc`) wired to `SqliteTemplateRepository.UpsertAsync` and multi-format clipboard copy; verify **Save Template** updates SQLite and refreshes Picker summaries while **Copy to Clipboard** copies the draft without altering storage.

## 3. Native Fluent CommandBar, WebView2 Host, Plain Text & Edit HTML Source

- [ ] 3.1 Host `WebView2` inside `TemplateEditorWindow` with dedicated `%LocalAppData%\SmartClipboard\WebView2` user data folder, virtual host mapping (`editor.smartclipboard.local`), `AreHostObjectsAllowed = false`, navigation blocking, and native WinUI 3 `CommandBar` (Text Style, Font Family, `8pt`–`72pt` Font Size, `B/I/U`, Text & Highlight Color flyouts, Bullet/Numbered Lists, Hyperlink dialog, Inline Image picker converting to base64 `data:` URI, and overflow for alignment, indentation, clear formatting, and **Edit HTML Source**); verify formatting commands sync toggle states bidirectionally and inserted local PNGs serialize as base64 data URIs.
- [ ] 3.2 Implement `Plain Text / Code` native monospace `TextBox` mode and Rich Text **Edit HTML Source** toggle (passing edited source through `HtmlSanitizationService` before reloading TipTap); verify switching between Rich Text, Edit HTML Source, and Plain Text preserves content cleanly without crashes or unsanitized scripts.

## 4. Variable Chip Authoring & Configuration Flyout

- [ ] 4.1 Wire accent **`Insert Variable`** (`Ctrl + Shift + X`) button and split/menu options for System Macros (`{{@date}}`, `{{@time}}`, `{{@clipboard}}`) in both Rich Text (inserts atomic chip wrapping selection) and Plain Text (inserts `{{$...}}` / `{{@...}}`); verify highlighting text and pressing `Ctrl + Shift + X` creates an atomic chip in Rich mode and `{{$Selection}}` in Plain mode.
- [ ] 4.2 Implement `VariableChipFlyout` anchored to clicked chip coordinates (`chipClicked` rect) allowing configuration of **Label**, **Default Value**, **Field Type** (`Single-line`, `Multi-line`, `Dropdown Choice` + choices editor), and optional **Required** toggle, propagating updates across all linked occurrences of the same variable name; verify edited metadata persists on save and renders accurately in `FillVariablesPage`.
