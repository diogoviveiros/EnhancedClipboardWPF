namespace SmartClipboard.Core.Templates;

/// <summary>Full persisted template including heavy bodies and variable metadata.</summary>
public sealed class TemplateRecord
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    public string Title { get; set; } = "";

    public List<string> Tags { get; set; } = new();

    public PasteMode PasteMode { get; set; } = PasteMode.RichTextHtml;

    public bool EnableVariables { get; set; } = true;

    /// <summary>Short plain-text preview shown in the Template Picker.</summary>
    public string PlainTextPreview { get; set; } = "";

    public string PlainTextBody { get; set; } = "";

    /// <summary>Rich HTML body with inline images embedded as base64 data URIs.</summary>
    public string HtmlBody { get; set; } = "";

    public List<VariableDefinition> Variables { get; set; } = new();

    public bool IsPinned { get; set; }

    public int SortOrder { get; set; }

    public DateTimeOffset CreatedUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedUtc { get; set; } = DateTimeOffset.UtcNow;
}
