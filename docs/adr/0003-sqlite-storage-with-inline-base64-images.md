---
status: accepted
---

# SQLite Local Storage with Inline Base64 Images

SmartClipboard stores all templates locally in a **SQLite** database (`Microsoft.Data.Sqlite` in WAL mode) at `%LocalAppData%\SmartClipboard\smartclipboard.db`, with inline images embedded directly as base64 `data:` URIs inside each template's `htmlBody`. Team sharing and backups use portable `.sctemplates.json` Template Packs.

## Considered Options

- **External `assets/` image folder**: Keeps the database smaller, but introduces asset lifecycle management (reference counting, orphan cleanup, rewriting image paths during export/import).
- **Single flat `templates.json` file**: Human-readable, but embedding base64 images turns the file into several megabytes that must be fully parsed on startup and rewritten on every pin, reorder, or title edit—threatening the `< 150 ms` invoke KPI and crash safety.

## Consequences

- Every template is completely self-contained, and volatile local/temp `file:///` image paths copied from Outlook or Word are converted to base64 on capture so signatures never rot.
- The Template Picker loads only lightweight metadata columns (`id`, `title`, `tags`, `format`, preview text, variable count, pin/sort state) in `< 5 ms`, fetching full `htmlBody` blobs on demand when pasting or editing.
- WAL mode provides atomic writes and straightforward schema evolution via `PRAGMA user_version`.
