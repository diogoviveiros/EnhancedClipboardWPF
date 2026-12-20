namespace SmartClipboard.Core.Templates;

/// <summary>How a template is placed on the clipboard when pasted.</summary>
public enum PasteMode
{
    /// <summary>Rich HTML body with formatting fidelity for Outlook/Teams.</summary>
    RichTextHtml,

    /// <summary>Monospace plain-text body (code snippets, raw text).</summary>
    PlainTextCode,
}
