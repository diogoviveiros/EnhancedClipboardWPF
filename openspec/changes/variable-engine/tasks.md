# Tasks

## 1. Tokenizer & Variable Parser (`SmartClipboard.Core`)

- [ ] 1.1 Implement `VariableScanner` single-pass tokenizer in `SmartClipboard.Core` supporting `{{$Name}}`, `{{@date}}`, `{{@time}}`, `{{@date:format}}`, `{{@time:format}}`, `{{@clipboard}}`, and `\{{$` / `\{{@` escapes while ignoring bare `{{...}}` and `${{...}}`; verify xUnit tests cover code collisions (Mustache, GitHub Actions, JSON, PowerShell), nested braces, and backslash escapes.
- [ ] 1.2 Implement `VariableParser` with per-template `EnableVariables` bypass, case-insensitive duplicate variable linking preserving first-appearance order, metadata reconciliation (`Label`, `DefaultValue`, `FieldType`, `Choices`, `IsRequired`), and `RequiresUserInput` detection for macro-only templates; verify xUnit tests pass across duplicate variables, macro-only templates, disabled flag, and stale metadata cleanup.

## 2. System Macro Evaluator & Validator

- [ ] 2.1 Implement `SystemMacroResolver` using injected `TimeProvider` / `CultureInfo` and `IClipboardTextProvider` for `{{@date}}`, `{{@time}}`, optional `.NET` format suffixes (with safe locale fallback on invalid format strings), and plain-text `{{@clipboard}}`; verify xUnit tests cover locale defaults, custom formats, invalid format fallback, and empty clipboard text.
- [ ] 2.2 Implement `VariableValidator` checking optional vs. `IsRequired` fields (rejecting null/whitespace on required variables while allowing blank optional fields); verify xUnit tests pass for valid, missing-required, and blank-optional input sets.

## 3. Multi-Format Substitutor & Live Preview Generator

- [ ] 3.1 Implement `VariableSubstitutor` taking a single macro snapshot and producing synchronized `ResolvedHtml` (unwrapping `<span data-sc-var>` / `<span data-sc-macro>` editor chip wrappers, HTML-escaping `& < > " '`, and converting `\r?\n` to `<br>`) and `ResolvedPlainText`; verify xUnit tests cover HTML escaping, multiline `<br>` conversion, chip-wrapper unwrapping, and HTML/plain-text consistency.
- [ ] 3.2 Implement `BuildLivePreviewSegments` returning typed `PreviewSegment` spans (`Static` vs. `Substituted`) for real-time native UI rendering without WebView2; verify xUnit tests confirm accurate segment boundaries for filled, default, blank, and macro-resolved tokens.
