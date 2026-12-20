# Tasks: Dual-Mode Template Editor

**Specification:** 0002 · **Branch:** `2-dual-mode-editor-webview2-tiptap`
**Status legend:** `[x]` = implemented and verified locally · `[~]` = code complete and compiling clean (C# surface compiled against real WinUI/WinRT/WebView2 reference assemblies); the "verify" clause needs a Windows run (XamlCompiler + WebView2 are Windows-only)

## 1. Editor web bundle (offline)

- [x] 1.1 Scaffold `SmartClipboard.EditorWeb` (TypeScript + TipTap): `index.html`, `src/main.ts`, `package.json`; configure the build to emit a single self-contained `editor.bundle.js` + `editor.css` into `SmartClipboard.WinUI/Assets/Editor/` with no CDN references.
  - `build.mjs` (esbuild, IIFE bundle) emits `editor.bundle.js` + `editor.css` into `SmartClipboard.WinUI/Assets/Editor/`; `verify-offline.mjs` asserts zero external URLs; 14 vitest tests pass (`test/editor.test.mjs`).
- [x] 1.2 Implement the bundle side of the bridge protocol: receive `loadDocument`, `execCommand`, `requestSnapshot`, `setTheme`; emit `ready`, `contentChanged`, `selectionStateChanged`, `chipClicked`, `warning`, `hotkey`.
  - `src/bridge.js` (protocol dispatcher + emitters), `src/main.js` (editor boot, chip click → `chipClicked`, Ctrl+S / Ctrl+Shift+V / Esc → `hotkey`).

## 2. Rich Text surface + editor window

- [~] 2.1 Add the WebView2 + TipTap dependency and create `TemplateEditorWindow` (Mica) hosting the bundle from app assets via a virtual host mapping; block all network navigation.
  - `Services/EditorWebViewBridge.cs`: virtual host `editor.smartclipboard` → `Assets/Editor`, user data folder pinned via `WEBVIEW2_USER_DATA_FOLDER`, `NavigationStarting`/`NewWindowRequested` cancel anything off-host; `TemplateEditorWindow.xaml` uses `DesktopAcrylicBackdrop`; assets copied via `Assets\**` in the csproj. Verify: window opens offline on a network-disabled machine (Windows).
- [~] 2.2 Implement the metadata bar: Title, Tags (TokenizingTextBox), Paste Mode toggle, Enable Variables toggle, Preview in Light Mode toggle.
  - `TitleBox`, `TagsBox` (TokenizingTextBox), `PasteModeBox`, `EnableVariablesSwitch`, `PreviewLightSwitch` in `TemplateEditorWindow.xaml`, bound through `TemplateEditorViewModel`. Verify: toggles update the preview and model live (Windows).
- [~] 2.3 Implement the Rich Text surface: TipTap document with variable chips rendered as atomic inline nodes; clicking a chip opens the rename flyout (rename updates every occurrence).
  - `src/extensions/variable-chip.js` (atomic inline node, `{{$Name}}` token round-trip) + `system-macro-chip.js` (`{{@date}}` etc.); chip click → host `ChipFlyout` (label / default / field type / choices / required) and `updateVariableChip` propagates rename + metadata to every linked occurrence — covered by vitest ("chips are atomic…", "renames every linked occurrence"). Verify on Windows: flyout positioning.
- [~] 2.4 Implement the formatting toolbar (bold, italic, underline, highlight swatches, lists, headings, link) driving TipTap commands; reflect active state in the surface.
  - `FormatBar` in the window XAML: block style, font family, real point sizes (8–72pt, `sc-font-size.js`), bold/italic/underline, text + highlight color pickers, bullet/numbered lists, link; active state flows via `selectionStateChanged` (vitest: "selection state sync"). Verify: toolbar state follows the caret (Windows).

## 3. Plain Text mode + HTML source

- [~] 3.1 Implement Plain Text mode: monospace editable rendering of the converted plain-text body; switching modes round-trips content without data loss.
  - `EditorSurface.RichText|PlainText|HtmlSource` in `TemplateEditorViewModel`: the webview's `contentChanged` text payload is cached (`_richPlainText`), `MonospaceBox` (Cascadia Code) edits it, switching back re-encodes lines into `HtmlBody`; chip tokens survive as raw `{{$Name}}` (vitest: "plain text extraction keeps raw tokens"). Verify: rich → plain → rich preserves text and variables (Windows).
- [~] 3.2 Implement "Edit HTML Source" escape hatch: raw HTML textarea with live parse errors surfaced as a warning banner; invalid HTML blocks save with an explanation.
  - `ToggleEditHtmlSource` snapshots sanitized HTML into the monospace box; `HtmlSanitizationService.Validate` (Core, unit-tested) flags malformed input; `EditorBanner` shows the warning and `CanSave` blocks Save. Verify: malformed HTML shows the banner and disables Save (Windows).

## 4. Save pipeline + integration

- [~] 4.1 Wire Save: validate → sanitize HTML (allowlist) → build `TemplateRecord` (title, tags, paste mode, variables enabled, content) → `ITemplateRepository.UpsertAsync` → close with success toast; Copy-now path copies rendered text to the clipboard.
  - `TemplateEditorViewModel.SaveAsync` (validate → sanitize → `SqliteTemplateRepository.UpsertAsync`), `CopyToClipboard` via `Windows.ApplicationModel.DataTransfer`; tray "New Template" → `TemplateEditorWindow.OpenNew` (App.xaml.cs). Verify: saved template appears in the tray list (Windows).
- [~] 4.2 Unsaved-changes guard: closing with unsaved edits prompts Save/Discard/Cancel; verify with all three choices.
  - `AppWindow.Closing` cancels and awaits `ShowUnsavedDialogAsync` (Save / Discard / Cancel); switching templates while dirty prompts the same dialog. Verify on Windows 11 with all three choices.
