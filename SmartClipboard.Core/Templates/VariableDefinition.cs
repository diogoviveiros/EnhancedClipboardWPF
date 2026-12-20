namespace SmartClipboard.Core.Templates;

/// <summary>
/// Author-defined metadata for one <c>{{{{$Name}}}}</c> variable, shared by
/// every linked occurrence of the variable inside a template.
/// </summary>
public sealed class VariableDefinition
{
    public string Name { get; set; } = "";

    public string DefaultValue { get; set; } = "";

    public VariableFieldType FieldType { get; set; } = VariableFieldType.SingleLine;

    /// <summary>Options shown when <see cref="FieldType"/> is <see cref="VariableFieldType.Dropdown"/>.</summary>
    public List<string> Choices { get; set; } = new();

    public bool Required { get; set; }
}
