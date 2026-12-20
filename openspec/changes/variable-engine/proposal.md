# Proposal

## Why

The legacy `EnhancedClipboardWPF` prototype relies on `[-->x<--]` delimiters that get HTML-entity-encoded into `[--&gt;x&lt;--]`, strips all newlines via regex before matching, prompts separately for duplicate variable names, and inserts raw unescaped text straight into HTML. SmartClipboard needs a dedicated, collision-resistant, HTML-safe variable and macro engine in `SmartClipboard.Core` that supports typed inputs, duplicate linking, system macros, and safe rich-text substitution without colliding with Mustache, Jinja, or GitHub Actions code templates.

## What Changes

- Standardize on HTML-safe, collision-resistant syntax: `{{$Name}}` for Template Variables and `{{@date}}`, `{{@time}}`, `{{@clipboard}}` for System Macros, with `\{{$` / `\{{@` backslash escaping and a per-template **Enable Variables** toggle.
- Support rich variable metadata: display label, default value, field type (`Single-line`, `Multi-line`, `Dropdown Choice`), duplicate variable linking (same `{{$Name}}` prompted once and substituted everywhere), and an optional **Required** flag (blank inputs allowed by default → empty string).
- Support dynamic System Macros: `{{@date}}` and `{{@time}}` defaulting to Windows locale short format with optional `.NET` format suffixes (e.g., `{{@date:yyyy-MM-dd}}`), plus `{{@clipboard}}` injecting plain text so it inherits surrounding template styling.
- Automatically detect macro-only templates (zero user `{{$Name}}` tokens) so callers can resolve and auto-paste immediately without prompting.
- HTML-escape all substituted values (and convert newlines to `<br>`) when resolving Rich Text HTML bodies, while preserving raw text for Plain Text output and live-preview token segments.

## Capabilities

### New Capabilities
- `variable-parsing`: Tokenization and extraction of `{{$Name}}` Template Variables, `{{@macro}}` System Macros, backslash escapes, duplicate linking, and typed variable metadata
- `variable-substitution`: Safe value resolution, HTML escaping, System Macro evaluation, required-field validation, and structured live-preview rendering

### Modified Capabilities
<!-- None -->

## Impact

- **Core Library (`SmartClipboard.Core`):** Pure `.NET 8` parser, validator, macro evaluator, and substitutor (`VariableParser`, `VariableSubstitutor`, `SystemMacroResolver`, `VariableDefinition`, `SubstitutionResult`).
- **Downstream Consumers:** Consumed by `template-picker-flyout` (Fill Variables View & native Live Preview), `dual-mode-template-editor` (Variable Chip sync & config flyout), and `storage-migration-and-sharing` (variable count & metadata extraction).
- **References:** [GLOSSARY.md](../../../GLOSSARY.md), [ADR-0004](../../../docs/adr/0004-collision-resistant-variable-syntax.md).
