# Tasks

## 1. Search & Filtering Engine (`SmartClipboard.Core`)

- [ ] 1.1 Implement `TemplateSearchService` in `SmartClipboard.Core` supporting weighted fuzzy matching across `Title`, `Tags`, and `PlainTextPreview`, single-select tag filtering (`All` or specific tag), and pinned-first ordering with `SortOrder` tie-breakers; verify xUnit tests pass for fuzzy ranking, tag filtering, empty query ordering, and pinned-top preservation.

## 2. Frameless Acrylic Picker Shell & Caret Positioning (`SmartClipboard.WinUI`)

- [ ] 2.1 Implement `CaretPositioningService` (UIA `TextPattern` with 25 ms timeout guard → `GetGUIThreadInfo` → `GetCursorPos()`, plus `AlwaysCursor` and `ActiveMonitorCenter` settings modes, DPI-aware monitor `rcWork` clamping); verify positioning tests/checks confirm zero off-screen clipping across multi-monitor DPI layouts and cursor fallback on Electron/Chrome windows.
- [ ] 2.2 Implement pre-warmed `TemplatePickerWindow` (`WindowEx`, `DesktopAcrylicBackdrop`, frameless rounded corners, 32×4 px top drag pill, `IsAlwaysOnTop`, `IsShownInSwitchers = false`, `Activated` lost-focus dismiss when unpinned, dragged-position memory when pinned, and `< 150 ms` warm show-to-focus); verify invoking via `Win + Alt + V` focuses search in `< 150 ms`, `Esc`/click-outside hides when unpinned, and pinned state persists across pastes.

## 3. Picker List Page, Cards, Reordering & Accelerators

- [ ] 3.1 Implement `PickerListPage` and `TemplatePickerViewModel` with auto-focused `AutoSuggestBox`, scrollable single-select `SelectorBar` tag filter (`All` + distinct tags), Pinned and Unpinned Fluent card sections (1-line title, variable-count badge, Paste Mode icon, 2-line `CharacterEllipsis` preview, hover/focus action group with `Pin`, `Edit`, `More (...)` containing `Duplicate` and Undo-backed `Delete`), and utility footer (`+ New Template`, `Pin Flyout`, `Settings`); verify cards render cleanly without clipping in Light, Dark, and High Contrast themes and Delete triggers a working Undo floating toast.
- [ ] 3.2 Wire pointer drag-and-drop (`CanReorderItems`) and `Alt + ↑` / `Alt + ↓` keyboard reordering persisted via `SqliteTemplateRepository.ReorderAsync`, plus keyboard accelerators (`↑`/`↓` seamlessly crossing Pinned/Unpinned, `Enter`, `Shift + Enter` plain-text force, `Ctrl + 1..9` mapped to visible top 9 cards with `Ctrl`-hold keycap overlay, `Ctrl + E`); verify all keyboard shortcuts complete the Golden Path with zero mouse input and reordered positions survive restart.

## 4. In-Place Fill Variables View & Native Live Preview

- [ ] 4.1 Implement `FillVariablesPage` and `FillVariablesViewModel` navigated in-place via `Frame` `SlideNavigationTransitionInfo` (`FromRight`) with Template Title, `← Back` / `Esc` navigation, dynamic typed inputs (`TextBox`, multi-line `TextBox`, `ComboBox` pre-filled with defaults, first field auto-focused), `IsRequired` inline validation, and `Tab` / `Enter` / `Ctrl + Enter` submission (propagating plain-text force flag); verify macro-only templates bypass this view while variable templates validate and resolve cleanly.
- [ ] 4.2 Add collapsible `Expander` native Live Preview in `FillVariablesPage` binding `VariableSubstitutor.BuildLivePreviewSegments` into a `RichTextBlock` with highlighted substituted runs; verify typing in any variable updates the preview in real time without instantiating WebView2.
