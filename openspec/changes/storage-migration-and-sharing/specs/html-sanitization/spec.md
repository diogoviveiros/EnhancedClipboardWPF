# Spec Delta

## Purpose

Ensures all captured and imported HTML template content is stripped of executable scripts and unsafe markup before storage or rendering while preserving rich email and document formatting.

## ADDED Requirements

### Requirement: Strip active script and injection vectors from HTML
The system SHALL sanitize every HTML payload captured from the clipboard or imported from a Template Pack or legacy file by removing `<script>`, `<iframe>`, `<object>`, `<embed>`, inline event handler attributes (`on*`), and `javascript:` URLs.

#### Scenario: Malicious script and event attributes are stripped on import
- **WHEN** a Template Pack contains HTML with `<script>alert(1)</script>`, `<img src="x" onerror="steal()">`, and `<a href="javascript:void(0)">click</a>`
- **THEN** the stored HTML removes the `<script>` tag, strips the `onerror` attribute, and strips the `javascript:` hyperlink target

### Requirement: Preserve rich email and document formatting
Sanitization SHALL preserve safe rich-text markup required for Outlook, Teams, Word, and browser fidelity, including headings, paragraphs, spans, bold/italic/underline, bulleted and numbered lists, tables, inline CSS formatting styles, `https://` / `mailto:` hyperlinks, and `data:image/*` or `https://` images.

#### Scenario: Formatted Outlook email signature survives sanitization intact
- **WHEN** a user captures an Outlook HTML email containing styled spans, a numbered list, an `https://` hyperlink, a signature layout `<table>`, and a base64 `data:image/png` logo
- **THEN** all formatting, links, table layout, and the inline image remain intact after sanitization
