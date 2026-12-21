using System.Text.Json.Serialization;

namespace SmartClipboard.Core.Templates;

/// <summary>
/// Author-defined metadata for one <c>{{{{$Name}}}}</c> variable, shared by
/// every linked occurrence of the variable inside a template.
/// </summary>
public sealed class VariableDefinition
{
    public string Name { get; set; } = "";

    /// <summary>Display label shown in the Fill Variables View; falls back to <see cref="Name"/> when empty.</summary>
    public string Label { get; set; } = "";

    public string DefaultValue { get; set; } = "";

    public VariableFieldType FieldType { get; set; } = VariableFieldType.SingleLine;

    /// <summary>Options shown when <see cref="FieldType"/> is <see cref="VariableFieldType.Dropdown"/>.</summary>
    public List<string> Choices { get; set; } = new();

    /// <summary>
    /// When true, the Fill Variables View blocks submission until a non-whitespace
    /// value is supplied. Stored as <c>Required</c> in SQLite rows and Template Packs.
    /// </summary>
    [JsonPropertyName("Required")]
    public bool IsRequired { get; set; }
}
