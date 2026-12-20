# Spec Delta

## Purpose

Defines safe resolution of Template Variables and System Macros into final Rich Text (HTML) and Plain Text outputs, including HTML escaping, macro evaluation, blank/required validation, and structured live-preview segments.

## ADDED Requirements

### Requirement: Safe HTML escaping on Rich Text substitution
When resolving a Rich Text HTML template, the substitutor SHALL HTML-escape all user variable values and `{{@clipboard}}` plain-text content (encoding `&`, `<`, `>`, `"`, `'`) and convert line breaks (`\r\n`, `\n`) into `<br>` elements.

#### Scenario: User input with special characters and line breaks does not break HTML
- **WHEN** a user enters `R&D <Team>\nLine 2` for `{{$Department}}` in an HTML template
- **THEN** the HTML output contains `R&amp;D &lt;Team&gt;<br>Line 2` while the paired plain-text output contains `R&D <Team>\nLine 2`

### Requirement: System Macro evaluation rules
The substitutor SHALL evaluate `{{@date}}` and `{{@time}}` using the current local clock in Windows locale short format unless a valid `.NET` format suffix (e.g., `{{@date:yyyy-MM-dd}}`) is specified, and SHALL evaluate `{{@clipboard}}` using the current plain-text clipboard content so it inherits surrounding template styling.

#### Scenario: Custom date format and clipboard macro resolve together
- **WHEN** a template contains `[{{@date:yyyy-MM-dd}}] {{@clipboard}}` on `2026-12-20` with clipboard plain text `ERR-404`
- **THEN** substitution produces `[2026-12-20] ERR-404`

#### Scenario: Invalid custom date format falls back safely
- **WHEN** a template contains `{{@date:invalid-format-%%%}}`
- **THEN** substitution does not throw and falls back to the locale short date format

### Requirement: Blank input and optional Required validation
By default, submitting a blank value for a Template Variable SHALL substitute an empty string; if a variable's optional **Required** flag is enabled, validation SHALL block submission until a non-whitespace value is supplied.

#### Scenario: Blank optional variable resolves to empty string
- **WHEN** `{{$CC Note}}` is optional and left blank on submit
- **THEN** substitution succeeds and replaces `{{$CC Note}}` with an empty string

#### Scenario: Blank required variable fails validation
- **WHEN** `{{$SR Number}}` is marked **Required** and left blank or whitespace-only
- **THEN** validation fails and identifies `SR Number` as missing without pasting

### Requirement: Structured live-preview output
The substitutor SHALL produce an ordered sequence of static-text and substituted-value segments for plain-text live preview so UI consumers can highlight live values without spinning up an HTML renderer.

#### Scenario: Live preview updates segments as user types
- **WHEN** the user enters `SR-9912` for `{{$SR Number}}`
- **THEN** the preview generator returns static and substituted segments where `SR-9912` is marked as a substituted span
