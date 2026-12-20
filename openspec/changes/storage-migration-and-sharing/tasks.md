# Tasks

## 1. SQLite Repository & Core Data Models

- [ ] 1.1 Define `TemplateRecord`, `TemplateSummary`, `PasteMode`, and `VariableDefinition` models in `SmartClipboard.Core` and add `Microsoft.Data.Sqlite`; verify `dotnet build SmartClipboard.Core` succeeds.
- [ ] 1.2 Implement `SqliteTemplateRepository` (WAL mode, `PRAGMA user_version` schema bootstrap, `PRAGMA auto_vacuum = INCREMENTAL`, `GetSummariesAsync`, `GetByIdAsync`, `UpsertAsync`, independent pinned/unpinned `ReorderAsync`, soft-delete `SoftDeleteAsync` / `RestoreAsync`, and startup purge of expired soft-deletes); verify xUnit integration tests pass against a temporary SQLite DB including `< 5 ms` summary query over large HTML payloads and Undo restore.

## 2. HTML Sanitization & Inline Image Conversion

- [ ] 2.1 Add `HtmlSanitizer` (`Ganss.Xss`) to `SmartClipboard.Core` and implement `HtmlSanitizationService` stripping `<script>`, `<iframe>`, `<object>`, `on*`, `javascript:`, and `data:image/svg+xml` while preserving email formatting tags, tables, inline styles, `https://`/`mailto:` links, and raster `data:image/*` base64 images; verify xUnit tests pass across XSS payloads and complex Outlook signature fixtures.
- [ ] 2.2 Implement `InlineImageInliner` helper in `SmartClipboard.Core` to convert accessible local file paths (`C:\...`, `file:///...`) in `<img src>` attributes into base64 `data:` URIs with graceful fallback for missing files; verify xUnit tests cover PNG/JPEG conversion and missing-file handling.

## 3. Portable Template Pack Export & Import

- [ ] 3.1 Implement `TemplatePackService` in `SmartClipboard.Core` for `.sctemplates.json` (`schemaVersion: 1`) serialization (filtering by all, selected IDs, or tags) and conflict-aware transactional import (`KeepBoth`, `SkipDuplicates`, `OverwriteMatching`) with mandatory HTML sanitization; verify xUnit tests cover round-trip export/import, all three conflict policies, and invalid/unsupported schema rejection.
- [ ] 3.2 Wire Settings Data & Migration UI in `SmartClipboard.WinUI`: Export filter dialog (All / By Tag / Selection) and Import preview checklist `ContentDialog` with duplicate policy selector; verify exporting and re-importing a pack with duplicate IDs honors each selected policy.

## 4. Legacy WPF Migration

- [ ] 4.1 Implement `LegacyWpfMigrator` in `SmartClipboard.Core` parsing `EnhancedClipboardWPF` `ClipboardItems.json`, stripping `CF_HTML` framing headers, converting `[-->x<--]` / `[--&gt;x&lt;--]` to `{{$x}}`, detecting mislabeled plain-text items, inlining local images, sanitizing HTML, and skipping File-type entries; verify xUnit tests pass against sample legacy payloads including empty files and mixed HTML/plain/file items.
- [ ] 4.2 Wire **Import legacy WPF `ClipboardItems.json`** button in Settings (`SmartClipboard.WinUI`) to file picker, `LegacyWpfMigrator`, and a completion summary dialog showing imported and skipped counts; verify importing a sample `ClipboardItems.json` populates SQLite and updates the Template Picker.
