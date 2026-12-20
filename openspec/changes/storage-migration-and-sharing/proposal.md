# Proposal

## Why

The legacy `EnhancedClipboardWPF` prototype stores all templates in an unversioned `Resources\ClipboardItems.json` file next to the executable with raw HTML blobs, brittle local `C:\...` image links, and no team sharing or HTML sanitization. Moving to WinUI 3 with self-contained inline base64 email signatures and an elevated WebView2 editor requires a fast, atomic SQLite storage layer, strict HTML sanitization on capture and import, portable `.sctemplates.json` Template Packs, and a clean one-time migrator for legacy WPF data.

## What Changes

- Add a versioned SQLite (WAL mode) repository at `%LocalAppData%\SmartClipboard\smartclipboard.db` storing template metadata, tags, variable definitions, plain-text previews, and full HTML/plain-text bodies with inline base64 `data:` URI images.
- Separate lightweight metadata queries (`< 5 ms` for the Template Picker) from on-demand full-body reads (loaded only when pasting or opening the Template Editor), with soft-delete support for Undo toasts.
- Add strict HTML sanitization (`HtmlSanitizer`) applied to all captured and imported HTML so untrusted scripts, event handlers, iframes, and `javascript:` URLs can never execute inside the elevated WebView2 editor.
- Add portable `.sctemplates.json` Template Pack export (by selected templates or tags) and import with a compact preview checklist supporting **Keep both as copy** (default), **Skip duplicates**, and **Overwrite matching IDs**.
- Add a manual legacy WPF migrator in Settings that imports `EnhancedClipboardWPF`'s `ClipboardItems.json`, converts `[--> x <--]` and `[--&gt; x &lt;--]` delimiters into `{{$x}}`, sanitizes HTML, and converts accessible local image paths into base64 `data:` URIs.

## Capabilities

### New Capabilities
- `template-repository`: Versioned SQLite local template persistence, lightweight metadata projection, lazy body loading, pin/sort ordering, and undoable deletion
- `html-sanitization`: Security sanitization of captured and imported HTML payloads while preserving rich email formatting and inline images
- `template-pack-sharing`: Portable `.sctemplates.json` Template Pack export and conflict-aware import workflow
- `legacy-wpf-migration`: On-demand migration of legacy `EnhancedClipboardWPF` `ClipboardItems.json` files into SmartClipboard

### Modified Capabilities
<!-- None -->

## Impact

- **Core Library (`SmartClipboard.Core`):** New data models (`TemplateRecord`, `TemplateSummary`, `VariableDefinition`, `TemplatePack`), `SqliteTemplateRepository`, `HtmlSanitizationService`, `TemplatePackService`, and `LegacyWpfMigrator`.
- **Dependencies:** `Microsoft.Data.Sqlite`, `HtmlSanitizer` (Ganss.Xss), `System.Text.Json`.
- **UI Wiring (`SmartClipboard.WinUI`):** Settings Data & Migration buttons, Import Preview `ContentDialog`, and Export tag/template picker dialog.
- **Storage Paths:** `%LocalAppData%\SmartClipboard\smartclipboard.db` (WAL + SHM files).
- **References:** [GLOSSARY.md](../../../GLOSSARY.md), [ADR-0003](../../../docs/adr/0003-sqlite-storage-with-inline-base64-images.md), [ADR-0004](../../../docs/adr/0004-collision-resistant-variable-syntax.md).
