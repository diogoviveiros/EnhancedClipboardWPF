# Design

## Context

See `proposal.md` for motivation. The variable engine is a pure `.NET 8` subsystem in `SmartClipboard.Core` with zero UI or Win32 dependencies (clipboard plain text and current time are injected via `ISystemMacroContext` / `TimeProvider` for deterministic unit testing). See [ADR-0004](../../../docs/adr/0004-collision-resistant-variable-syntax.md) for syntax rationale.

## Goals / Non-Goals

**Goals:**
- Provide a single-pass deterministic scanner/tokenizer handling `{{$Name}}`, `{{@macro}}`, `{{@macro:format}}`, and `\{{$` / `\{{@` escapes without regex catastrophic backtracking.
- Guarantee synchronized substitution across both `htmlBody` and `plainTextBody` using the exact same macro snapshot (so `{{@time}}` and `{{@clipboard}}` never drift between HTML and plain-text clipboard formats).
- Keep substitution fast enough for real-time keystroke-by-keystroke live preview (`< 1 ms` per keystroke).

**Non-Goals:**
- Conditional logic, loops, arithmetic expressions, or scripting inside templates (e.g., full Handlebars/Liquid).
- Rich HTML splicing for `{{@clipboard}}` (explicitly plain text so pasted snippets inherit template typography).

## Decisions

### 1. Hand-Written Single-Pass Scanner Over Complex Regex
- **Choice:** Implement `VariableScanner` as a linear $O(n)$ scanner recognizing:
  - Escapes: `\{{$` → literal `{{$`, `\{{@` → literal `{{@`.
  - User variables: `{{$` followed by 1..100 non-brace/non-newline characters, closed by `}}`. Trimmed name is canonical key (`StringComparer.OrdinalIgnoreCase`).
  - System macros: `{{@` followed by `date`, `time`, or `clipboard`, optionally `:format` (for `date`/`time`), closed by `}}`. Unknown `@` names are left as literal text so future macros or accidental `@` text never crash.
- **Rationale:** Avoids regex edge cases around nested braces (`{{${{foo}}}}`), handles backslash escaping unambiguously, and directly emits typed token streams (`LiteralToken`, `VariableToken`, `MacroToken`) reusable for HTML substitution, plain-text substitution, and highlighted Live Preview spans.

### 2. Shared Macro Snapshot Across Multi-Format Paste
- **Choice:** `VariableSubstitutor.Resolve(template, userInputs, macroContext)` evaluates `{{@date}}`, `{{@time}}`, and `{{@clipboard}}` once up front into an immutable snapshot, then renders both `ResolvedHtml` (HTML-escaped + `\r?\n` → `<br>`) and `ResolvedPlainText` (raw text) from that snapshot.
- **Rationale:** Guarantees the `CF_HTML` and `CF_UNICODETEXT` clipboard flavors match byte-for-byte in meaning even across a minute boundary.

### 3. Metadata Reconciliation Model
- **Choice:** `VariableDefinition` stores `Name`, `Label` (defaults to `Name`), `DefaultValue`, `FieldType` (`SingleLine`, `MultiLine`, `Dropdown`), `Choices` (`IReadOnlyList<string>`), and `IsRequired` (`bool`, default `false`).
- When parsing a template, `VariableParser.ExtractVariables(template)` reconciles tokens discovered in `htmlBody` / `plainTextBody` with persisted `template.Variables`: matching definitions keep their config; newly typed `{{$Foo}}` tokens receive default `SingleLine` metadata automatically; stale definitions no longer present in the body are omitted from prompts.

### 4. HTML Escaping & TipTap Variable Chip Representation
- **Choice:** In `htmlBody`, TipTap serializes Variable Chips as inline `<span data-sc-var="Customer Name">{{$Customer Name}}</span>` (or macro `<span data-sc-macro="date" data-sc-format="yyyy-MM-dd">{{@date:yyyy-MM-dd}}</span>`). Before writing final paste HTML, the substitutor unwraps the editor chip wrapper `<span>` cleanly so Outlook/Teams receive clean inline text inheriting surrounding `<p>`/`<span>` styles rather than leftover chip pill styles or `data-sc-*` attributes.

## Risks / Trade-offs

- **User types `{{$Name}}` inside an HTML attribute (e.g., hyperlink `href`)** → Escaping quotes (`&quot;`) prevents attribute breakout; document that URLs in variables are supported via standard text replacement and sanitized if saved.
- **Unknown macro typos like `{{@dte}}`** → Treated as literal text (not an error) and surfaced only via Editor's Variable Chip autocomplete for valid macros.
