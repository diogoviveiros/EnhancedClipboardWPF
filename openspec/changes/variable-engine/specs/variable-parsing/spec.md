# Spec Delta

## Purpose

Defines the syntax, escaping, deduplication, and metadata extraction rules for Template Variables (`{{$Name}}`) and System Macros (`{{@date}}`, `{{@time}}`, `{{@clipboard}}`) across Rich Text and Plain Text templates.

## ADDED Requirements

### Requirement: Collision-resistant HTML-safe variable and macro syntax
The parser SHALL recognize `{{$Name}}` as a Template Variable and `{{@date}}`, `{{@time}}`, and `{{@clipboard}}` (with optional `:format` suffix on date/time) as System Macros, while ignoring bare Mustache `{{Name}}` and GitHub Actions `${{ expr }}` tokens.

#### Scenario: User variables and system macros are extracted while code braces are ignored
- **WHEN** a template contains `Hello {{$Customer Name}}, ticket {{$SR Number}} opened on {{@date:yyyy-MM-dd}} with ${{ github.sha }} and {{mustache}}`
- **THEN** the parser extracts Template Variables `Customer Name` and `SR Number`, extracts System Macro `date` with format `yyyy-MM-dd`, and leaves `${{ github.sha }}` and `{{mustache}}` untouched as literal text

### Requirement: Backslash escaping and per-template variable toggle
The parser SHALL treat `\{{$...}}` and `\{{@...}}` as escaped literals (rendering without the leading backslash on substitution) and SHALL skip all variable and macro parsing when a template's **Enable Variables** flag is disabled.

#### Scenario: Escaped token is preserved as literal output
- **WHEN** a template contains `\{{$NotAVariable}}`
- **THEN** the parser does not prompt for `NotAVariable` and substitution outputs literal `{{$NotAVariable}}`

#### Scenario: Disabled Enable Variables flag bypasses all parsing
- **WHEN** a template has **Enable Variables** set to false and contains `{{$Customer}}` and `{{@date}}`
- **THEN** the parser reports zero variables and zero macros, and outputs the body verbatim

### Requirement: Duplicate variable linking and typed metadata
Repeated occurrences of the same `{{$Name}}` (trimmed, case-insensitive match) within one template SHALL collapse into a single prompt entry preserving first-appearance order and merging stored metadata (label, default value, field type `Single-line`/`Multi-line`/`Dropdown Choice`, dropdown options, and optional `Required` flag).

#### Scenario: Duplicate variable appears twice in one template
- **WHEN** a template references `{{$Customer Name}}` in the greeting and again in the closing paragraph
- **THEN** the parser returns a single unique variable entry for `Customer Name` linked to both occurrences

### Requirement: Macro-only template detection
The parser SHALL distinguish templates requiring user input from templates containing only System Macros so macro-only templates can be resolved without prompting.

#### Scenario: Template with only system macros requires no prompt
- **WHEN** a template contains `Logged at {{@date}} {{@time}}: {{@clipboard}}` and no `{{$...}}` tokens
- **THEN** the parser reports `requiresUserInput = false` while still listing the three System Macros for resolution
