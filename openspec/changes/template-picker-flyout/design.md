# Design

## Context

See `proposal.md` for motivation. The Template Picker is SmartClipboard's highest-frequency surface and must stay strictly `< 150 ms` from hotkey press to interactive focus ([ADR-0002](../../../docs/adr/0002-dual-mode-editor-webview2-tiptap-and-native-picker.md)). It is implemented as a single pre-warmed, reusable, pure-native WinUI 3 `WindowEx` (never instantiating WebView2).

## Goals / Non-Goals

**Goals:**
- Pre-warm and reuse one `TemplatePickerWindow` instance (show/hide rather than construct/destroy) so warm invoke latency stays well under 50–100 ms.
- Record target `GetForegroundWindow()` before showing the Picker so paste always returns focus to the right app.
- Keep search, tag filtering, and Live Preview allocation-light and strictly native WinUI 3.

**Non-Goals:**
- Rendering rich HTML or inline images inside the Picker or Live Preview (WebView2 is restricted to the Editor).
- Multi-select tag filtering (deliberately single-select `All` + tags for speed in a ~380px flyout).

## Decisions

### 1. Pre-Warmed Single `TemplatePickerWindow` with In-Place `Frame` Navigation
- **Choice:** Create `TemplatePickerWindow` (`WindowEx`, `DesktopAcrylicBackdrop`, `OverlappedPresenter` with `IsResizable = false`, `HasBorder = true`, `SetBorderAndTitleBar(true, false)`, `IsAlwaysOnTop = true`, `IsShownInSwitchers = false`) hidden at startup and reuse it on every invoke. Inside, a `Frame` switches between `PickerListPage` and `FillVariablesPage` using `SlideNavigationTransitionInfo` (`FromRight`).
- **Rationale:** Eliminates XAML visual-tree creation cost on hotkeys, keeps invoke latency `< 150 ms`, and matches Windows 11 `Win + V` aesthetics.

### 2. Caret-to-Cursor Positioning Chain (`CaretPositioningService`)
- **Choice:** Before showing the Picker:
  1. Capture `targetHwnd = GetForegroundWindow()`.
  2. If `IsPinned && _lastPinnedPosition.HasValue`, reuse `_lastPinnedPosition`.
  3. Else check `AppSettings.PickerAnchorMode`:
     - `CaretWithCursorFallback` (default): Try UI Automation `FocusedElement` → `TextPattern.GetSelection()[0].GetBoundingRectangles()` → fallback to Win32 `GetGUIThreadInfo` caret rect (`ClientToScreen`) → fallback to `GetCursorPos()`.
     - `AlwaysCursor`: Use `GetCursorPos()`.
     - `ActiveMonitorCenter`: Center on `MonitorFromWindow(targetHwnd, MONITOR_DEFAULTTONEAREST)` work area.
  4. Clamp final `(x, y, width, height)` inside the target monitor's `rcWork` (respecting per-monitor DPI scaling).
- **Rationale:** UIA caret lookups fail silently in Chromium/Electron apps; explicit fallback to mouse cursor + monitor clamping guarantees the Picker never spawns at `(0,0)` or off-screen.

### 3. Fuzzy Search & Pinned Ordering (`TemplateSearchService` in `SmartClipboard.Core`)
- **Choice:** Lightweight subsequence + substring weighted scorer in `SmartClipboard.Core` scoring matches on `Title` (highest weight) > `Tags` > `PlainTextPreview`, preserving the invariant that all matching `IsPinned == true` cards sort ahead of `IsPinned == false` cards, with `SortOrder` as tie-breaker.
- **Ctrl-Hold Keycap Overlay:** Track `Window.CoreWindow` / root `KeyDown`/`KeyUp` for `VirtualKey.Control` to toggle visibility of subtle `1`–`9` badges on the top 9 rendered `ListView` items; pressing `Ctrl + D1..D9` (or `NumPad1..NumPad9`) activates `VisibleItems[slot - 1]`.

### 4. Native Live Preview in `FillVariablesPage`
- **Choice:** Render `PreviewSegment` items returned by `VariableSubstitutor.BuildLivePreviewSegments(...)` directly into a `RichTextBlock` (`Paragraph` containing plain `Run`s for static text and bold/accent-tinted `Run`s for substituted values) inside an `Expander` ("Live preview").
- **Rationale:** Zero WebView2 overhead and instant `< 1 ms` updates on every keystroke.

## Risks / Trade-offs

- **UIA `GetFocusedElement` can occasionally stall on hung apps** → Run UIA caret lookup with a tight ~25 ms budget / cancellation guard and immediately fall back to `GetCursorPos()` so hung third-party apps never break the `< 150 ms` invoke KPI.
- **Drag-and-drop across Pinned/Unpinned boundary in a single `ListView`** → Either render Pinned and Unpinned in two stacked reorderable `ListView`s (cleanest section isolation) or auto-update `IsPinned` if dropped across sections; two stacked `ListView`s (with seamless `↑/↓` keyboard focus crossing between them) keeps independent ordering crystal clear.
