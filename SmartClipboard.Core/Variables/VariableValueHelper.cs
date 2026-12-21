using SmartClipboard.Core.Templates;

namespace SmartClipboard.Core.Variables;

/// <summary>Shared substitution helpers used by the substitutor and the live preview.</summary>
internal static class VariableValueHelper
{
    /// <summary>
    /// Resolves the value for one variable: the submitted input when the (case-insensitive)
    /// name is present — blank inputs substitute as empty string — otherwise the stored
    /// default, otherwise empty.
    /// </summary>
    internal static string ResolveValue(
        VariableToken token,
        IReadOnlyDictionary<string, string?> userInputs,
        IReadOnlyDictionary<string, VariableDefinition>? definitions)
    {
        if (userInputs.TryGetValue(token.Name, out var submitted))
        {
            return submitted ?? "";
        }

        if (definitions is not null && definitions.TryGetValue(token.Name, out var definition))
        {
            return definition.DefaultValue ?? "";
        }

        return "";
    }

    /// <summary>Indexes persisted definitions by their canonical case-insensitive name.</summary>
    internal static Dictionary<string, VariableDefinition> BuildDefinitionIndex(TemplateRecord template) =>
        template.Variables.ToDictionary(v => v.Name, v => v, StringComparer.OrdinalIgnoreCase);
}

/// <summary>Minimal HTML text escaping for values spliced into Rich Text bodies.</summary>
internal static class HtmlEscapeHelper
{
    /// <summary>Escapes <c>&amp; &lt; &gt; " '</c> so values cannot break out of text nodes or attributes.</summary>
    internal static string Escape(string value) =>
        value
            .Replace("&", "&amp;")
            .Replace("<", "&lt;")
            .Replace(">", "&gt;")
            .Replace("\"", "&quot;")
            .Replace("'", "&#39;");

    /// <summary>Escapes the value and converts <c>\r\n</c> / <c>\n</c> line breaks to <c>&lt;br&gt;</c>.</summary>
    internal static string EscapeForHtml(string value) =>
        Escape(value).Replace("\r\n", "<br>").Replace("\n", "<br>");
}
