using System.Globalization;

namespace SmartClipboard.Core.Variables;

/// <summary>
/// Immutable snapshot of every System Macro value needed by one paste operation.
/// Built once by <see cref="SystemMacroResolver.CreateSnapshot"/> so the Rich Text
/// and Plain Text renderings of the same paste never drift (e.g., across a minute
/// boundary or a clipboard change).
/// </summary>
public sealed class MacroSnapshot
{
    private readonly Dictionary<string, string> _values;

    internal MacroSnapshot(Dictionary<string, string> values)
    {
        _values = values;
    }

    /// <summary>Returns the pre-resolved text for one macro invocation.</summary>
    public string Resolve(MacroToken token) => _values[token.Key];
}

/// <summary>
/// Evaluates <c>{{@date}}</c>, <c>{{@time}}</c>, and <c>{{@clipboard}}</c> using an
/// injected <see cref="TimeProvider"/>, <see cref="CultureInfo"/>, and
/// <see cref="IClipboardTextProvider"/>. Invalid <c>.NET</c> format suffixes fall
/// back to the locale short format instead of throwing.
/// </summary>
public sealed class SystemMacroResolver
{
    private readonly TimeProvider _timeProvider;
    private readonly CultureInfo _culture;
    private readonly IClipboardTextProvider _clipboardText;

    public SystemMacroResolver(
        TimeProvider? timeProvider = null,
        CultureInfo? culture = null,
        IClipboardTextProvider? clipboardText = null)
    {
        _timeProvider = timeProvider ?? TimeProvider.System;
        _culture = culture ?? CultureInfo.CurrentCulture;
        _clipboardText = clipboardText ?? new EmptyClipboardTextProvider();
    }

    /// <summary>
    /// Evaluates each distinct macro in <paramref name="macros"/> exactly once —
    /// the clock is read once and the clipboard is fetched once for the whole snapshot.
    /// </summary>
    public MacroSnapshot CreateSnapshot(IEnumerable<MacroToken> macros)
    {
        ArgumentNullException.ThrowIfNull(macros);

        var now = TimeZoneInfo.ConvertTime(_timeProvider.GetUtcNow(), _timeProvider.LocalTimeZone);
        string? clipboard = null;
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var macro in macros)
        {
            if (values.ContainsKey(macro.Key))
            {
                continue;
            }

            var value = macro.Macro switch
            {
                "date" => FormatDate(now, macro.Format),
                "time" => FormatTime(now, macro.Format),
                "clipboard" => clipboard ??= _clipboardText.GetPlainText() ?? "",
                _ => macro.Text,
            };
            values[macro.Key] = value;
        }

        return new MacroSnapshot(values);
    }

    private string FormatDate(DateTimeOffset now, string? format) =>
        Format(now, format, _culture.DateTimeFormat.ShortDatePattern);

    private string FormatTime(DateTimeOffset now, string? format) =>
        Format(now, format, _culture.DateTimeFormat.ShortTimePattern);

    private string Format(DateTimeOffset now, string? format, string localePattern)
    {
        if (format is not null)
        {
            try
            {
                return now.ToString(format, _culture);
            }
            catch (FormatException)
            {
                // Unknown suffix characters: fall back to the locale short format.
            }
        }

        return now.ToString(localePattern, _culture);
    }

    private sealed class EmptyClipboardTextProvider : IClipboardTextProvider
    {
        public string GetPlainText() => "";
    }
}
