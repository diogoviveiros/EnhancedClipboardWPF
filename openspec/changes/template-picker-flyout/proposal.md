# Proposal

## Why

The legacy WPF `MainWindow` is a flat opaque dark-gray box with sharp 1px white borders, clipped text with no ellipsis, a permanent right-hand action column (`...`, `↑`, `↓`, `X`) consuming ~15% of every card, no search or tags, and a separate modal popup (`InsertTemplateContent`) for filling variables. SmartClipboard needs a sub-150 ms, pure-native WinUI 3 Acrylic **Template Picker** flyout with instant keyboard search, clean Fluent cards, pinned-top ordering, `Ctrl + 1..9` quick-paste, and an in-place **Fill Variables View**.

## What Changes

- Build a frameless, rounded-corner Acrylic **Template Picker** flyout (`DesktopAcrylicBackdrop`, 100% native WinUI 3 with zero WebView2 dependency) anchored near the active text caret with fallback to the mouse cursor (clamped to active monitor bounds), remembering dragged position while pinned.
- Add an auto-focused fuzzy search bar (`AutoSuggestBox`) and a single-row scrollable single-select tag bar (`All` + user tags).
- Redesign template cards with a 1-line title, accent variable-count pill, Paste Mode icon, 2-line ellipsis-trimmed preview, and hover/focus-reveal actions (`Pin`, `Edit`, `More (...)` containing `Duplicate` and Undo-backed `Delete`), removing the permanent vertical action column.
- Sort **Pinned Templates** to the top section (independently reorderable via drag-and-drop and `Alt + ↑` / `Alt + ↓`) and wire full keyboard-first accelerators (`↑/↓`, `Enter`, `Shift + Enter` force plain text, `Ctrl + 1..9` mapped to the visible top 9 cards with `Ctrl`-hold keycap hints, `Ctrl + E`).
- Replace the legacy modal variable dialog with an in-place `Frame` slide transition to the **Fill Variables View** featuring typed inputs (`TextBox`, multi-line `TextBox`, `ComboBox`), required-field validation, `Tab`/`Enter`/`Ctrl + Enter` submission, and a collapsible native plain-text **Live Preview**.
- Add a slim utility footer with `+ New Template`, `Pin Flyout`, and `Settings`.

## Capabilities

### New Capabilities
- `picker-flyout-shell`: Frameless Acrylic Template Picker windowing, caret-to-cursor spatial positioning, pin memory, and dismiss behavior
- `picker-search-and-cards`: Auto-focused fuzzy search, single-select tag filtering, Fluent template cards, pinned ordering, drag/keyboard reordering, and keyboard accelerators
- `inline-fill-variables-view`: In-place Template Picker variable substitution view with typed inputs, validation, and collapsible native Live Preview

### Modified Capabilities
<!-- None -->

## Impact

- **UI Project (`SmartClipboard.WinUI`):** `TemplatePickerWindow`, `PickerListPage`, `FillVariablesPage`, `TemplatePickerViewModel`, `FillVariablesViewModel`, `CaretPositioningService` (UIA `TextPattern` + `GetGUIThreadInfo` + monitor clamping).
- **Core Library (`SmartClipboard.Core`):** Fuzzy search/scoring helper (`TemplateSearchService`) with unit tests.
- **Dependencies:** Consumes `template-repository` (`GetSummariesAsync`, `GetByIdAsync`, `ReorderAsync`, `SoftDeleteAsync`), `variable-engine`, `floating-toasts` (Delete Undo), and `quick-capture-and-clipboard` (paste execution).
- **References:** [GLOSSARY.md](../../../GLOSSARY.md), [ADR-0002](../../../docs/adr/0002-dual-mode-editor-webview2-tiptap-and-native-picker.md).
