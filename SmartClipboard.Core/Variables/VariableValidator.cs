using SmartClipboard.Core.Templates;

namespace SmartClipboard.Core.Variables;

/// <summary>Outcome of validating submitted Fill Variables View inputs.</summary>
public sealed record VariableValidationResult(bool IsValid, IReadOnlyList<string> MissingRequiredVariables)
{
    internal static VariableValidationResult Success { get; } = new(true, Array.Empty<string>());
}

/// <summary>
/// Checks submitted inputs against the template's variable definitions: optional
/// variables accept blank values (substituted as empty strings), while variables
/// flagged <c>IsRequired</c> must receive a non-whitespace value before pasting.
/// </summary>
public static class VariableValidator
{
    public static VariableValidationResult Validate(
        IReadOnlyList<VariableDefinition> variables,
        IReadOnlyDictionary<string, string?> userInputs)
    {
        ArgumentNullException.ThrowIfNull(variables);
        ArgumentNullException.ThrowIfNull(userInputs);

        // Variable names are canonical case-insensitive, so submitted inputs are
        // matched the same way no matter which comparer the caller's dictionary used.
        var lookup = userInputs.ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.OrdinalIgnoreCase);

        List<string>? missing = null;
        foreach (var variable in variables)
        {
            if (!variable.IsRequired)
            {
                continue;
            }

            if (!lookup.TryGetValue(variable.Name, out var value) || string.IsNullOrWhiteSpace(value))
            {
                (missing ??= []).Add(variable.Name);
            }
        }

        return missing is null
            ? VariableValidationResult.Success
            : new VariableValidationResult(false, missing);
    }
}
