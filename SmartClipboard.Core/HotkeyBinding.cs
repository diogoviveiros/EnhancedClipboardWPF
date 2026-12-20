using System.Text.Json;
using System.Text.Json.Serialization;

namespace SmartClipboard.Core;

/// <summary>
/// A global hotkey combination: modifier flags plus a virtual-key name
/// (e.g. <c>Win + Alt + V</c>). Serialized as a single string such as
/// <c>"Win+Alt+V"</c>.
/// </summary>
[JsonConverter(typeof(HotkeyBindingJsonConverter))]
public sealed record HotkeyBinding
{
    public HotkeyModifiers Modifiers { get; }

    /// <summary>Normalized (upper-case) virtual-key name, e.g. <c>V</c>, <c>F12</c>.</summary>
    public string Key { get; }

    public HotkeyBinding(HotkeyModifiers modifiers, string key)
    {
        Key = (key ?? string.Empty).Trim().ToUpperInvariant();
        Modifiers = modifiers;
    }

    public override string ToString()
    {
        var parts = new List<string>(5);
        if (Modifiers.HasFlag(HotkeyModifiers.Win)) parts.Add("Win");
        if (Modifiers.HasFlag(HotkeyModifiers.Control)) parts.Add("Ctrl");
        if (Modifiers.HasFlag(HotkeyModifiers.Alt)) parts.Add("Alt");
        if (Modifiers.HasFlag(HotkeyModifiers.Shift)) parts.Add("Shift");
        parts.Add(Key);
        return string.Join('+', parts);
    }

    /// <summary>
    /// Parses strings like <c>"Win+Alt+V"</c> or <c>"ctrl+shift+f12"</c>.
    /// Modifier tokens may appear in any order; exactly one key token is required.
    /// </summary>
    public static bool TryParse(string? value, out HotkeyBinding? binding)
    {
        binding = null;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var modifiers = HotkeyModifiers.None;
        string? key = null;
        foreach (var rawToken in value.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            switch (rawToken.ToUpperInvariant())
            {
                case "ALT":
                    modifiers |= HotkeyModifiers.Alt;
                    break;
                case "CTRL":
                case "CONTROL":
                    modifiers |= HotkeyModifiers.Control;
                    break;
                case "SHIFT":
                    modifiers |= HotkeyModifiers.Shift;
                    break;
                case "WIN":
                case "WINDOWS":
                    modifiers |= HotkeyModifiers.Win;
                    break;
                default:
                    if (key is not null)
                    {
                        return false; // more than one key token
                    }

                    key = rawToken.ToUpperInvariant();
                    break;
            }
        }

        if (key is null)
        {
            return false;
        }

        binding = new HotkeyBinding(modifiers, key);
        return true;
    }
}

internal sealed class HotkeyBindingJsonConverter : JsonConverter<HotkeyBinding>
{
    public override HotkeyBinding? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String ||
            !HotkeyBinding.TryParse(reader.GetString(), out var binding) ||
            binding is null)
        {
            throw new JsonException("Invalid hotkey binding string.");
        }

        return binding;
    }

    public override void Write(Utf8JsonWriter writer, HotkeyBinding value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.ToString());
}
