namespace SmartClipboard.Core.Templates;

/// <summary>
/// Lightweight listing row for the Template Picker: never carries the full
/// HTML or plain-text bodies so listing stays fast with large base64 images.
/// </summary>
public sealed class TemplateSummary
{
    public string Id { get; set; } = "";

    public string Title { get; set; } = "";

    public List<string> Tags { get; set; } = new();

    public PasteMode PasteMode { get; set; }

    public bool EnableVariables { get; set; }

    /// <summary>Number of persisted variable definitions; drives the card's variable-count badge.</summary>
    public int VariableCount { get; set; }

    public string PlainTextPreview { get; set; } = "";

    public bool IsPinned { get; set; }

    public int SortOrder { get; set; }

    public DateTimeOffset UpdatedUtc { get; set; }
}
