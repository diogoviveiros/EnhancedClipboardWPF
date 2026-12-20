---
status: accepted
---

# Collision-Resistant, HTML-Safe Variable Syntax (`{{$Name}}` and `{{@macro}}`)

Template Variables use `{{$Name}}` and System Macros use `{{@date}}`, `{{@time}}`, and `{{@clipboard}}` (with optional `.NET` format suffixes such as `{{@date:yyyy-MM-dd}}`). Literal sequences are escaped with `\{{$`, and each template also has an "Enable Variables" toggle.

## Considered Options

- **Bare Mustache `{{Name}}`**: Familiar, but collides frequently with Mustache, Handlebars, Jinja, Vue, and GitHub Actions (`${{ ... }}`) inside code/YAML templates.
- **Legacy WPF `[-->x<--]`**: Contains `<` and `>`, which get HTML-entity-encoded into `[--&gt;x&lt;--]` inside HTML payloads, making parsing brittle.
- **`[[Name]]` or `%%Name%%` or `«Name»`**: `[[...]]` collides with Bash tests and Obsidian/Wiki links; `%%...%%` collides with Windows batch loops and `printf`; `«...»` has zero code collisions but cannot be typed directly on standard US keyboards.

## Consequences

- The syntax contains no `<`, `>`, or `&`, so it survives HTML serialization untouched without entity-encoding hacks.
- Prefixing `$` (user input) vs. `@` (system macro) makes macro-only templates trivially detectable so they skip the Fill Variables View and auto-paste immediately.
- Legacy WPF migration in Settings maps both `[-->x<--]` and `[--&gt;x&lt;--]` to `{{$x}}`.
