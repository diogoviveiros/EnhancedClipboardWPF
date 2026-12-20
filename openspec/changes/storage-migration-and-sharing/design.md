# Design

## Context

See `proposal.md` for motivation. SmartClipboard embeds inline images directly as base64 `data:` URIs inside `htmlBody` ([ADR-0003](../../../docs/adr/0003-sqlite-storage-with-inline-base64-images.md)) and renders template HTML inside an elevated WebView2 editor ([ADR-0001](../../../docs/adr/0001-unpackaged-elevated-winui3-with-shared-core.md), [ADR-0002](../../../docs/adr/0002-dual-mode-editor-webview2-tiptap-and-native-picker.md)). All data layer, sanitizer, pack serializer, and migrator logic lives in `SmartClipboard.Core` for full cross-platform xUnit test coverage.

## Goals / Non-Goals

**Goals:**
- Deliver `< 5 ms` Picker metadata loads even with large base64 email signatures in the database.
- Guarantee atomic writes and forward-compatible schema migrations via SQLite WAL + `PRAGMA user_version`.
- Enforce HTML sanitization at every untrusted boundary (capture, pack import, legacy import).
- Provide lossless portable `.sctemplates.json` pack sharing and clean legacy WPF migration.

**Non-Goals:**
- Cloud sync / OneDrive synchronization service in v1.
- External `assets/` image folder management (explicitly rejected in ADR-0003).
- Importing legacy `FileItems.json` file-drop entries (explicitly cut in ADR-0006).

## Decisions

### 1. SQLite Schema (`smartclipboard.db`, WAL Mode, `PRAGMA user_version = 1`)
- **Table `templates`:**
  - `id TEXT PRIMARY KEY` (GUID string)
  - `title TEXT NOT NULL`
  - `tags_json TEXT NOT NULL DEFAULT '[]'`
  - `paste_mode TEXT NOT NULL` (`'RichHtml'` | `'PlainText'`)
  - `enable_variables INTEGER NOT NULL DEFAULT 1`
  - `plain_text_preview TEXT NOT NULL` (first ~240 normalized chars for fast Picker rendering & fuzzy search)
  - `plain_text_body TEXT NOT NULL`
  - `html_body TEXT` (nullable for PlainText templates; holds sanitized HTML + base64 images)
  - `variables_json TEXT NOT NULL DEFAULT '[]'` (serialized `VariableDefinition[]`)
  - `is_pinned INTEGER NOT NULL DEFAULT 0`
  - `sort_order INTEGER NOT NULL DEFAULT 0`
  - `is_deleted INTEGER NOT NULL DEFAULT 0` (soft-delete flag for Undo toast window; purged on toast expiry or next startup)
  - `created_utc TEXT NOT NULL`, `updated_utc TEXT NOT NULL`
- **Index:** `CREATE INDEX idx_templates_picker ON templates (is_deleted, is_pinned DESC, sort_order ASC);`
- **Rationale:** `GetSummariesAsync()` selects every column *except* `html_body` and `plain_text_body`, keeping Picker startup tiny and fast even if signatures total tens of megabytes.

### 2. HTML Sanitization Policy (`Ganss.Xss.HtmlSanitizer`)
- **Choice:** Configure a dedicated `HtmlSanitizationService` in `SmartClipboard.Core` allowing standard block/inline formatting tags, `<table>`/`<thead>`/`<tbody>`/`<tr>`/`<td>`/`<th>`, `<a>`, `<img>`, safe CSS properties (`color`, `background-color`, `font-family`, `font-size`, `font-weight`, `font-style`, `text-decoration`, `text-align`, `margin*`, `padding*`, `border*`, `width`, `height`), URI schemes `https`, `http`, `mailto`, and `data` (restricted strictly to `data:image/png|jpeg|gif|webp;base64,`, disallowing `data:image/svg+xml` which can carry `<script>`!).
- **Rationale:** Blocks XSS/script execution inside elevated WebView2 while preserving Outlook/Word/Teams HTML signatures.

### 3. Template Pack JSON Format (`.sctemplates.json`)
- **Envelope:** `{ "schemaVersion": 1, "exportedUtc": "...", "appVersion": "...", "templates": [ ... ] }`.
- **Conflict Policies:**
  - `KeepBoth` (default): assigns a fresh GUID `id` and appends ` (Imported)` if an identical title already exists.
  - `SkipDuplicates`: skips items whose `id` already exists in active templates.
  - `OverwriteMatching`: replaces existing template row matching `id` inside a single SQLite transaction.
- **Sanitization on Import:** Every imported `htmlBody` is passed through `HtmlSanitizationService` before persistence.

### 4. Legacy WPF Migrator (`LegacyWpfMigrator`)
- **Input:** Parses `EnhancedClipboardWPF`'s `ClipboardItems.json` (`[{ "clipboardItem": { "body": "...", "type": 1|2|3|4, "data": "..." }, "index": 0 }]`).
- **Conversion:**
  - Strips legacy `CF_HTML` clipboard framing header (`Version:0.9...StartFragment...`) to extract clean inner HTML fragment.
  - Converts `[--&gt;Name&lt;--]` and `[-->Name<--]` via regex to `{{$Name}}`.
  - Resolves accessible local `<img src="...">` paths to base64 `data:` URIs (leaving broken local paths cleaned with a warning count).
  - Detects mislabeled plain-text items (legacy WPF had a bug marking plain text as `ContentType.RTF = 2` without RTF headers) and imports them as `PlainText`.
  - Skips `ContentType.File = 4` entries cleanly and returns a structured `MigrationReport`.

## Risks / Trade-offs

- **SVG data URIs can contain embedded JavaScript** → Disallow `data:image/svg+xml` in sanitizer allow-list; allow raster formats (`png`, `jpeg`, `gif`, `webp`).
- **Large base64 images bloating SQLite file after many deletions** → Run incremental/periodic `PRAGMA auto_vacuum = INCREMENTAL` and purge expired `is_deleted = 1` rows on app startup.
- **Legacy `ClipboardItems.json` encoding quirks** → Handle empty/zero-byte files (as observed in the current WPF repo) gracefully by returning zero imported items without throwing.
