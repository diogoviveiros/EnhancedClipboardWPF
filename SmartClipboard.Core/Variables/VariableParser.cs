using SmartClipboard.Core.Templates;

namespace SmartClipboard.Core.Variables;

/// <summary>Outcome of extracting variables and macros from one template body pair.</summary>
public sealed class VariableExtractionResult
{
    /// <summary>
    /// Unique variables in first-appearance order, reconciled with the persisted
    /// definitions (stale definitions are omitted).
    /// </summary>
    public IReadOnlyList<VariableDefinition> Variables { get; init; } = Array.Empty<VariableDefinition>();

    /// <summary>Distinct System Macros referenced by the template, in first-appearance order.</summary>
    public IReadOnlyList<MacroToken> Macros { get; init; } = Array.Empty<MacroToken>();

    /// <summary>
    /// False for macro-only (and empty) templates so callers can resolve and
    /// auto-paste without opening the Fill Variables View.
    /// </summary>
    public bool RequiresUserInput { get; init; }
}

/// <summary>
/// Extracts <c>{{$Name}}</c> Template Variables and System Macros from a template's
/// Rich Text and Plain Text bodies, reconciles them with persisted metadata, and
/// detects macro-only templates. All parsing is skipped when the template's
/// Enable Variables flag is off.
/// </summary>
public static class VariableParser
{
    /// <summary>
    /// Scans <paramref name="template"/>'s bodies and returns the reconciled variable
    /// list, distinct macro list, and whether user input is required.
    /// </summary>
    public static VariableExtractionResult ExtractVariables(TemplateRecord template)
    {
        ArgumentNullException.ThrowIfNull(template);

        if (!template.EnableVariables)
        {
            return new VariableExtractionResult { RequiresUserInput = false };
        }

        var stored = template.Variables.ToDictionary(v => v.Name, v => v, StringComparer.OrdinalIgnoreCase);
        var variables = new List<VariableDefinition>();
        var seenVariables = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var macros = new List<MacroToken>();
        var seenMacros = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var token in VariableScanner.Scan(template.HtmlBody)
                     .Concat(VariableScanner.Scan(template.PlainTextBody)))
        {
            switch (token)
            {
                case VariableToken variable:
                    if (seenVariables.Add(variable.Name))
                    {
                        variables.Add(Reconcile(variable, stored));
                    }

                    break;

                case MacroToken macro when seenMacros.Add(macro.Key):
                    macros.Add(macro);
                    break;
            }
        }

        return new VariableExtractionResult
        {
            Variables = variables,
            Macros = macros,
            RequiresUserInput = variables.Count > 0,
        };
    }

    private static VariableDefinition Reconcile(VariableToken token, Dictionary<string, VariableDefinition> stored)
    {
        // Matching persisted definitions keep their configured label, default,
        // field type, choices, and required flag; newly typed tokens receive
        // default Single-line metadata automatically.
        if (stored.TryGetValue(token.Name, out var definition))
        {
            if (string.IsNullOrWhiteSpace(definition.Label))
            {
                definition.Label = definition.Name;
            }

            return definition;
        }

        return new VariableDefinition
        {
            Name = token.Name,
            Label = token.Name,
            FieldType = VariableFieldType.SingleLine,
        };
    }
}
