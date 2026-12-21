using CommunityToolkit.Mvvm.ComponentModel;
using SmartClipboard.Core.Templates;
using SmartClipboard.Core.Variables;

namespace SmartClipboard.WinUI.ViewModels;

/// <summary>One Fill Variables input: definition metadata plus live value and validation state.</summary>
public sealed partial class VariableFieldViewModel : ObservableObject
{
    public VariableFieldViewModel(VariableDefinition definition) => Definition = definition;

    public VariableDefinition Definition { get; }

    public string Name => Definition.Name;

    public string Label => string.IsNullOrWhiteSpace(Definition.Label) ? Definition.Name : Definition.Label;

    public bool IsDropdown => Definition.FieldType == VariableFieldType.Dropdown;

    public bool IsMultiLine => Definition.FieldType == VariableFieldType.MultiLine;

    public IReadOnlyList<string> Choices => Definition.Choices;

    public string DefaultValue => Definition.DefaultValue;

    public bool IsRequired => Definition.IsRequired;

    /// <summary>Inline validation message shown under the field while <see cref="HasError"/>.</summary>
    public string ErrorText => $"{Label} is required.";

    [ObservableProperty]
    private string text = "";

    [ObservableProperty]
    private int selectedChoiceIndex = -1;

    [ObservableProperty]
    private bool hasError;

    /// <summary>Current value regardless of control type (dropdowns read the selected choice).</summary>
    public string CurrentValue => IsDropdown
        ? SelectedChoiceIndex >= 0 && SelectedChoiceIndex < Choices.Count
            ? Choices[SelectedChoiceIndex]
            : ""
        : Text;
}

/// <summary>
/// Fill Variables View logic: typed controls per variable (single-line, multi-line,
/// dropdown pre-filled with defaults), required-field validation, substitution
/// through the variable engine, and the plain-text live preview segments.
/// </summary>
public sealed class FillVariablesViewModel
{
    private readonly SystemMacroResolver _macroResolver = new();

    public FillVariablesViewModel(TemplateRecord record, bool forcePlainText)
    {
        Record = record;
        ForcePlainText = forcePlainText;
        Fields = VariableParser.ExtractVariables(record).Variables
            .Select(definition => new VariableFieldViewModel(definition)
            {
                Text = definition.DefaultValue,
                SelectedChoiceIndex = IndexOfDefault(definition),
            })
            .ToList();
    }

    public TemplateRecord Record { get; }

    /// <summary>Shift + Enter initiated the flow: paste strictly as plain text.</summary>
    public bool ForcePlainText { get; }

    public string Title => Record.Title;

    public IReadOnlyList<VariableFieldViewModel> Fields { get; }

    /// <summary>Marks blank Required fields and returns whether submission may proceed.</summary>
    public bool Validate()
    {
        var valid = true;
        foreach (var field in Fields)
        {
            field.HasError = field.IsRequired && string.IsNullOrWhiteSpace(field.CurrentValue);
            valid &= !field.HasError;
        }

        return valid;
    }

    public void ClearError(VariableFieldViewModel field) => field.HasError = false;

    public Dictionary<string, string?> BuildInputs() =>
        Fields.ToDictionary(f => f.Name, f => (string?)f.CurrentValue, StringComparer.OrdinalIgnoreCase);

    public SubstitutionResult Resolve() =>
        VariableSubstitutor.Resolve(Record, BuildInputs(), _macroResolver);

    public IReadOnlyList<PreviewSegment> BuildLivePreviewSegments() =>
        VariableSubstitutor.BuildLivePreviewSegments(Record, BuildInputs(), _macroResolver);

    private static int IndexOfDefault(VariableDefinition definition)
    {
        if (definition.FieldType != VariableFieldType.Dropdown)
        {
            return -1;
        }

        var index = definition.Choices.FindIndex(
            choice => string.Equals(choice, definition.DefaultValue, StringComparison.Ordinal));
        return index;
    }
}
