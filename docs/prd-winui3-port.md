# Product Requirements Document (PRD): SmartClipboard — WinUI 3 Port & Fluent Redesign

> **Domain Vocabulary:** See [GLOSSARY.md](../GLOSSARY.md) for canonical terms.
> **Key Architecture Decisions:** See [docs/adr/](./adr/) (`0001`–`0006`).

---

## 1. Overview & Migration Objectives

Porting **SmartClipboard** from the legacy `EnhancedClipboardWPF` prototype to **WinUI 3 (Windows App SDK, `.NET 8`)** transforms it into a native Windows 11 utility matching Fluent Design 2 aesthetics, sub-second responsiveness, and keyboard-first ergonomics—while avoiding namespace collision with Microsoft PowerToys' *Advanced Paste*.

* **Primary Goal:** Make template retrieval, variable substitution, and pasting a sub-2-second, keyboard-driven interaction inside a modern Windows 11 flyout.
* **Aesthetic Goal:** Replace legacy Win32/WPF chrome with **Fluent Design 2** materials (`DesktopAcrylicBackdrop`, `MicaBackdrop`), system theme synchronization (Light, Dark, High Contrast), `Segoe UI Variable` typography, and `Segoe Fluent Icons`.
* **Target Performance KPIs:**
  * **Cold/Warm Picker Invoke Latency:** `< 150 ms` from hotkey press to interactive search focus (Picker remains 100% native WinUI 3 with zero WebView2 dependency).
  * **Zero-Mouse Completion:** 100% of the Golden Path (search, select, fill variables, paste) executable strictly via keyboard.
  * **Rich Format Fidelity:** 100% preservation of hyperlinks, numbered lists, font styles, tables, and inline images (such as email signatures) when pasting into Outlook, Teams, Word, or browsers.
* **Repository & Packaging Architecture:**
  * **Side-by-side projects:** Add `SmartClipboard.Core` (`.NET 8` class library for testable domain logic) and `SmartClipboard.WinUI` (`.NET 8` WinUI 3 app) alongside the existing `EnhancedClipboardWPF` project.
  * **Unpackaged & Elevated:** `WindowsPackageType=None`, running elevated (UAC / Task Scheduler with highest privileges at login) so `SendInput` works reliably even into Administrator PowerShell/Terminal windows ([ADR-0001](./adr/0001-unpackaged-elevated-winui3-with-shared-core.md)).
  * **v1 Scope Boundary:** Rich Text (HTML) and Plain Text templates only. Legacy File templates (`FileItems.json`) and hardcoded AI/Copilot stubs (`Copilot.xaml`, `CopilotPrompts.xaml`) are excluded from v1; an optional **Edit HTML Source** toggle is kept in the Editor overflow menu ([ADR-0006](./adr/0006-v1-scope-excludes-file-templates-and-ai.md)).

---

## 2. Diagnostic Audit of Legacy WPF Prototype

| Surface | Legacy WPF Issues | Impact on User Experience |
| :--- | :--- | :--- |
| **Template Picker Flyout** | Flat opaque dark gray surface with sharp 1px white borders; manual drag bars; raw `X` text close button; clipped bold white text with no ellipsis; permanent right-hand action column (`...`, `↑`, `↓`, `X`) on every card; no search bar, titles, tags, or shortcut hints; no tray icon or single-instance guard. | Feels heavy and dated next to Windows 11's `Win + V`; wastes ~15% horizontal space per card; breaks down beyond 5–6 templates; impossible to discover or cleanly exit in the background. |
| **Template Editor** | Dark title bar paired abruptly with a legacy light-gray Win32 toolbar and stark white `mshtml` canvas; opaque HTML font-size dropdown (`1`–`7`); raw text buttons (`Save Template`, `Copy but Don't Save`, `[-->x<--]`); unwired title input; local `C:\...` image paths that break on paste; raw `[-->x<--]` delimiters that get HTML-encoded to `[--&gt;x&lt;--]`. | Jarring theme clash; 1990s word-processor feel; unclear save vs. copy actions; brittle text delimiters and rotting local image paths. |
| **Capture & Paste Pipeline** | Hardcoded `Ctrl + Alt + C/V` (AltGr collision, throws unhandled exception on conflict); fixed `Thread.Sleep(600)` on capture; plain-text capture mislabeled as `RTF` and crashes HTML wrapper on paste; no clipboard restoration. | Unreliable capture timing, crashes on plain-text templates, and overwrites the user's clipboard on every use. |

---

## 3. WinUI 3 Design System & Window Topology

All surfaces adopt native Windows 11 conventions and `ThemeResource` tokens (zero hardcoded hex colors):

* **Window Topology (3 Dedicated Lightweight Surfaces):**
  1. **Template Picker** (`DesktopAcrylicBackdrop`, frameless rounded-corner `AppWindow`, `ThemeShadow`, `ExtendsContentIntoTitleBar = true`): Pure native WinUI 3 — never loads WebView2.
  2. **Template Editor** (`MicaBackdrop`, single reusable resizable `AppWindow` with custom `AppTitleBar`): Hosts WebView2/TipTap for Rich Text mode and native monospace `TextBox` for Plain Text mode; prompts on unsaved changes when switching templates ([ADR-0002](./adr/0002-dual-mode-editor-webview2-tiptap-and-native-picker.md)).
  3. **Settings** (`MicaBackdrop`, single-instance `AppWindow` with `SettingsCard` layout): General/Startup, Hotkeys, Clipboard Preservation, Positioning, Import/Export, and Legacy Migration.
* **Color & Elevation Tokens:** Bind exclusively to WinUI 3 `ThemeResource` tokens (`CardBackgroundFillColorDefaultBrush`, `CardStrokeColorDefaultBrush`, `AccentFillColorDefaultBrush`, `TextFillColorSecondaryBrush`, `LayerFillColorDefaultBrush`).
* **Typography & Iconography:** `Segoe UI Variable` (`BodyStrongTextBlockStyle` for titles, `BodyTextBlockStyle` for previews, `CaptionTextBlockStyle` for badges/hints) and `Segoe Fluent Icons` (`FontIcon` / `SymbolIcon`).
* **Spatial Positioning:** Anchor near the active text caret (`UI Automation TextPattern` / `GetGUIThreadInfo`), falling back to the **mouse cursor** clamped within the active monitor's work area. Remember the last dragged position only while the flyout is **pinned**, with a Settings override to always open at cursor or active monitor center.

---

## 4. Feature Specification (Phased Roadmap)

### Phase 1: WinUI 3 Shell, System Tray, Backdrop & Hotkey Foundation

1. **Application Shell & Single-Instance Tray Lifecycle:**
   * Migrate to WinUI 3 (`Microsoft.WindowsAppSDK`) using `AppWindow` / `OverlappedPresenter` (`WinUIEx` helpers) for native rounded corners, drop shadows, and per-monitor DPI scaling.
   * Run as a single-instance background tray app (`H.NotifyIcon.WinUI`): starts minimized to the system tray; left-click opens the Template Picker; right-click menu provides **New Template**, **Settings**, and **Exit**.
   * Optional **"Run at Windows startup"** toggle in Settings backed by a Windows Task Scheduler task configured with highest privileges (no UAC prompt at login).
2. **Dismiss & Drag Behavior:** Minimal top drag region (32×4px rounded pill handle) and standard Windows dismiss (`Esc` or clicking outside when unpinned).
3. **Default Global Hotkeys & Conflict Handling:**
   * Default to **`Win + Alt + V`** (Invoke Template Picker) and **`Win + Alt + C`** (Quick-Capture), avoiding `AltGr`, Windows OS (`Win + V`), browser/VS Code (`Ctrl + Shift + V`), and PowerToys (`Win + Shift + V/C`) collisions.
   * Fully customizable in Settings. If registration fails on startup or rebind, never throw an unhandled exception—display a floating conflict toast linking straight to Settings.
4. **Custom Acrylic Floating Toasts:**
   * Render non-focus-stealing feedback toasts (Quick-Capture confirmation, Delete Undo, Hotkey conflict) using a lightweight `WS_EX_NOACTIVATE` WinUI 3 Acrylic window anchored bottom-right of the active monitor (~4s auto-dismiss with interactive **Edit** / **Undo** buttons) ([ADR-0005](./adr/0005-custom-acrylic-floating-toasts.md)).

---

### Phase 2: Template Picker Flyout Overhaul

1. **Auto-Focused Search & Tag Filter Header:**
   * Compact `AutoSuggestBox` automatically focused on invoke for instant fuzzy filtering across titles, tags, and plain-text previews.
   * Single-row scrollable **single-select** tag bar (`All` + user tags) beneath search.
2. **Card-Based Template Layout (`ListView`):**
   * Fluent cards (`CornerRadius="8"`, `Padding="12"`, 8px vertical spacing).
   * **Header Row:** Bold 1-line **Template Title** (auto-generated from the first ~40 chars if unnamed), compact accent-tinted **Variable Pill** (e.g., `2 variables` when user variables exist), and format icon (Rich Text vs. Plain Text).
   * **Body Preview:** 2-line muted preview (`TextFillColorSecondaryBrush`, `TextTrimming="CharacterEllipsis"`).
   * **Hover/Focus Actions:** Floating button group (`Pin`, `Edit`, `More (...)`) revealed on hover or keyboard focus; `Delete` (with Undo floating toast) and `Duplicate` live in the `...` `MenuFlyout`.
3. **Pinned Section & Reordering:**
   * **Pinned Templates** always sort to the top section, independently reorderable from unpinned templates.
   * Native `ListView` drag-and-drop reordering (`CanReorderItems="True"`, subtle left-edge grip on hover) plus `Alt + ↑` / `Alt + ↓` keyboard reordering.
4. **Keyboard-First Accelerators:**
   * `↑` / `↓`: Navigate cards.
   * `Enter`: Paste immediately if no user variables exist (resolving any system macros silently), or transition to the Fill Variables View.
   * `Shift + Enter`: Force-paste as Plain Text regardless of Paste Mode.
   * `Ctrl + 1` through `Ctrl + 9`: Instant quick-paste for the **currently visible top 9 cards** (including after search/tag filtering), displaying subtle `1–9` keycap badges when `Ctrl` is held.
   * `Ctrl + E`: Open selected template in the Template Editor.
5. **Flyout Footer Bar:** Slim utility bar with **`+ New Template`**, **`Pin Flyout`** (keeps Picker open for rapid multi-pasting and remembers dragged position), and **`Settings`**.

---

### Phase 3: Dual-Mode Template Editor & Variable Engine

1. **Unified Theme-Aware Editor Window:**
   * Single reusable `MicaBackdrop` window with `LayerFillColorDefaultBrush` canvas container and a **"Preview in Light Mode"** toggle for authoring HTML emails destined for light Outlook backgrounds while working in Dark Mode.
2. **Template Metadata Bar:**
   * **Template Title**, **Tags** (`TokenizingTextBox`), **Paste Mode** (`Rich Text / HTML` vs. `Plain Text / Code`), and a per-template **"Enable Variables"** toggle (lets raw code/YAML templates disable variable parsing cleanly).
3. **Dual-Mode Editing Surface:**
   * **Rich Text / HTML Mode:** Bundled offline **WebView2** hosting **TipTap / ProseMirror** (configured with tables, inline styles, links, lists, inline images, and custom atomic **Variable Chip** nodes). Locked down with a strict CSP, `AreHostObjectsAllowed = false`, and explicit `%LocalAppData%\SmartClipboard\WebView2` user data folder ([ADR-0002](./adr/0002-dual-mode-editor-webview2-tiptap-and-native-picker.md)).
   * **Plain Text / Code Mode:** Native WinUI 3 monospace `TextBox`.
   * **Native Fluent Formatting Toolbar:** Single WinUI 3 `CommandBar` bridging to WebView2 via `PostWebMessageAsJson`: Text Style (`Paragraph` / `Heading`), Font Family & Point Size (`8pt`–`72pt`), `B / I / U`, Text & Highlight Color flyouts, Lists (`Bullet` / `Numbered`), Hyperlink, Inline Image (converted to base64 `data:` URI), and accent **`Insert Variable`** (`Ctrl + Shift + X`). Overflow (`...`) holds alignment, indentation, clear formatting, and **Edit HTML Source**.
4. **Collision-Resistant Variable & Macro Engine ([ADR-0004](./adr/0004-collision-resistant-variable-syntax.md)):**
   * **Syntax:** `{{$Name}}` for Template Variables; `{{@date}}`, `{{@time}}`, and `{{@clipboard}}` for System Macros; `\{{$` backslash escaping for literal output.
   * **Variable Chips & Config Flyout:** Clicking a Variable Chip opens a lightweight `Flyout` configuring **Label**, **Default Value**, **Field Type** (`Single-line`, `Multi-line`, `Dropdown Choice`), and optional **Required** toggle (off by default—blank inputs substitute empty string). Reusing the same `{{$Name}}` links all occurrences to one input.
   * **Injection & Formatting Rules:**
     * User variable inputs are **HTML-escaped** in Rich Text templates (`&`, `<`, `>`, quotes; newlines converted to `<br>`) so user input never breaks markup.
     * `{{@clipboard}}` injects plain text (HTML-escaped in Rich Text templates) so it inherits surrounding template styling cleanly.
     * `{{@date}}` and `{{@time}}` default to Windows locale short format and support optional `.NET` format suffixes (e.g., `{{@date:yyyy-MM-dd}}`, `{{@time:HH:mm}}`).
5. **Editor Footer Actions:**
   * Primary Accent: **`Save Template`** (`Ctrl + S`).
   * Secondary: **`Copy to Clipboard`** (copies current draft without saving).
   * Tertiary: **`Cancel`** (`Esc`, guarded by an unsaved-changes `ContentDialog`).

---

### Phase 4: Inline Variable Substitution, Quick-Capture & Clipboard Preservation

1. **In-Place Fill Variables View (No Modal Pop-Up):**
   * Selecting a template with user variables transitions the Template Picker smoothly in-place (`Frame` slide-from-right) to the **Fill Variables View** showing Template Title, `← Back`, stacked `TextBox` / `ComboBox` controls (first field auto-focused), and `Tab` / `Enter` (final field) or `Ctrl + Enter` (any field) instant paste.
   * Templates containing **only System Macros** skip the Fill Variables View and auto-paste immediately.
   * **Collapsible Live Preview:** Native WinUI 3 plain-text preview (`RichTextBlock`) updating in real time with substituted values highlighted—keeping WebView2 out of the flyout.
2. **Reliable Quick-Capture (`Win + Alt + C`):**
   * Waits for modifier keys to release, snapshots prior clipboard, records `GetClipboardSequenceNumber()`, dispatches `SendInput(Ctrl + C)`, and polls for sequence change up to ~400 ms.
   * If a selection was captured: converts any local/temp `file:///` image sources in HTML to base64 `data:` URIs, sanitizes HTML, saves immediately with an auto-generated title (~40 chars), restores the prior clipboard (when Clipboard Preservation is enabled), and shows a floating toast (**Edit** / **Undo**).
   * If nothing was selected (sequence unchanged): falls back to saving the current clipboard text/HTML with a **"Saved from clipboard"** floating toast (**Edit** / **Undo**).
3. **Multi-Format Paste & Clipboard Preservation:**
   * Populate clipboard with **both** properly framed `CF_HTML` (`HtmlFormatHelper.CreateHtmlFormat`) and plain-text fallback (`SetText`) for Rich Text templates, or plain text only for Plain Text mode / `Shift + Enter`.
   * Record `GetForegroundWindow()` prior to showing the Picker; on paste, hide Picker, restore foreground focus (`SetForegroundWindow`), verify modifiers are released, and dispatch `SendInput(Ctrl + V)`.
   * **Clipboard Preservation (enabled by default):** Snapshots common formats (Plain Text, HTML, RTF, Image, FileDrop) up to a ~10 MB cap and restores after a **450 ms** delay (configurable in Settings to accommodate async Electron/Office consumers).

---

### Phase 5: SQLite Persistence, Sanitization, Sharing & Legacy Migration

1. **SQLite Local Storage ([ADR-0003](./adr/0003-sqlite-storage-with-inline-base64-images.md)):**
   * Store templates in `%LocalAppData%\SmartClipboard\smartclipboard.db` (`Microsoft.Data.Sqlite`, WAL mode, schema versioned via `PRAGMA user_version`).
   * Core columns: `id`, `title`, `tags_json`, `paste_mode`, `enable_variables`, `plain_text_preview`, `plain_text_body`, `html_body` (with inline base64 images), `variables_json`, `is_pinned`, `sort_order`, `created_utc`, `updated_utc`.
   * Picker queries lightweight metadata only (`< 5 ms`); full `html_body` loads on demand.
2. **HTML Sanitization (Capture & Import):**
   * Every captured and imported HTML payload passes through `HtmlSanitizer` (stripping `<script>`, `<iframe>`, `<object>`, `on*` event attributes, and `javascript:` URLs while preserving safe formatting tags, `<table>`, inline `style`, `<a>`, and `data:image/*` / `https://` `<img>` tags).
3. **Template Pack Import / Export (`.sctemplates.json`):**
   * Export selected templates or tags into a portable `.sctemplates.json` pack.
   * Import displays a compact preview checklist with collision policy options: **Keep both as copy** (default), **Skip duplicates**, or **Overwrite matching IDs**.
4. **Legacy WPF Migration:**
   * Settings provides a manual **"Import legacy WPF `ClipboardItems.json`"** button that parses old `EnhancedClipboardWPF` exports, converts `[--> x <--]` and `[--&gt; x &lt;--]` markers to `{{$x}}`, sanitizes HTML, converts accessible local image paths to base64, and imports them into SQLite.

---

## 5. Updated Golden Path

1. **Capture:** User highlights frequent text in Outlook or VS Code and presses `Win + Alt + C`. A subtle Acrylic floating toast confirms capture with **Edit** and **Undo** actions while leaving the prior clipboard intact.
2. **Refine (One-Time Setup):** User clicks **Edit** to open the Mica **Template Editor**, adds title `Initial Support Outreach` and tag `Support`, highlights a placeholder, and presses `Ctrl + Shift + X` to turn it into an atomic `{{$SR Number}}` Variable Chip.
3. **Invoke:** Next time the template is needed, the user presses `Win + Alt + V`. The native Acrylic **Template Picker** appears near the caret/cursor in `< 150 ms` with search auto-focused.
4. **Select:** User types `init` and presses `Enter` (or presses `Ctrl + 1` on a visible pinned/filtered card).
5. **Fill Variables:** The flyout slides smoothly to the **Fill Variables View** with `SR Number` focused. User types the ticket number and hits `Enter`.
6. **Insert & Restore:** The Picker closes, focus returns to Outlook (or Administrator Terminal), the full formatted HTML (including links, lists, and base64 email signature) is pasted via `Ctrl + V`, and the previous clipboard item is quietly restored 450 ms later.

---

## 6. Key Technical Stack

| Layer | Technology / Package |
| :--- | :--- |
| **Core Library (`SmartClipboard.Core`)** | `.NET 8`, `Microsoft.Data.Sqlite`, `System.Text.Json`, `HtmlSanitizer` |
| **UI Shell (`SmartClipboard.WinUI`)** | `.NET 8`, `Microsoft.WindowsAppSDK`, `CommunityToolkit.Mvvm`, `CommunityToolkit.WinUI.Controls` (`TokenizingTextBox`, `SettingsCard`), `WinUIEx`, `H.NotifyIcon.WinUI` |
| **Rich Text Editor** | `WebView2` hosting bundled offline TipTap / ProseMirror (table, inline-style, custom Variable Chip node extensions) |
| **Win32 Interop** | `RegisterHotKey`, `SendInput`, `GetForegroundWindow` / `SetForegroundWindow`, `GetClipboardSequenceNumber`, UIA `TextPattern` / `GetGUIThreadInfo`, `WS_EX_NOACTIVATE` |
