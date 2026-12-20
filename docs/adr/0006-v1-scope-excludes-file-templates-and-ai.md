---
status: accepted
---

# Exclude File Templates and AI/Copilot Stubs from v1 Scope

SmartClipboard v1 focuses exclusively on Rich Text (HTML) and Plain Text templates. The legacy WPF prototype's half-wired file drop templates (`FileItems.json`) and hardcoded AI prompt stubs (`Copilot.xaml`, `CopilotPrompts.xaml`) are intentionally excluded from the WinUI 3 port, while the legacy "Edit HTML Source" escape hatch is retained in the Editor overflow menu.

## Considered Options

- **Port all legacy WPF features**: Preserves parity on paper, but adds file-path staleness edge cases and requires designing, authenticating, and maintaining a real AI provider integration that is unrelated to sub-2-second template retrieval.
- **Cut HTML Source view as well**: Simplifies the Editor slightly, but leaves users with no escape hatch when pasted Outlook/Word HTML contains stubborn markup quirks.

## Consequences

- Keeps the SQLite schema, Picker UI, and Editor tightly focused on text and HTML fidelity.
- Prevents future contributors from assuming `FileItems.json` or `Copilot.xaml` in `EnhancedClipboardWPF` were accidentally omitted from the port.
