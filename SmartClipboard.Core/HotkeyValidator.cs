using System.Text.RegularExpressions;

namespace SmartClipboard.Core;

/// <summary>
/// Validates hotkey bindings before registration: at least one modifier plus a
/// recognized virtual key, and distinct bindings for the Invoke and Capture actions.
/// </summary>
public static partial class HotkeyValidator
{
    // A-Z, 0-9, or F1-F24.
    [GeneratedRegex("^(?:[A-Z0-9]|F([1-9]|1[0-9]|2[0-4]))$")]
    private static partial Regex VirtualKeyPattern();

    /// <summary>
    /// Validates a single binding: requires at least one modifier and a recognized
    /// virtual key. Returns a user-facing reason via <paramref name="error"/> when invalid.
    /// </summary>
    public static bool TryValidate(HotkeyBinding binding, out string? error)
    {
        if (binding.Modifiers == HotkeyModifiers.None)
        {
            error = $"The shortcut \"{binding}\" must include at least one modifier (Ctrl, Alt, Shift, or Win).";
            return false;
        }

        if (binding.Key.Length == 0)
        {
            error = "The shortcut must include a key (for example, V or F12).";
            return false;
        }

        if (!VirtualKeyPattern().IsMatch(binding.Key))
        {
            error = $"\"{binding.Key}\" is not a supported key. Use a letter, digit, or function key (F1-F24).";
            return false;
        }

        error = null;
        return true;
    }

    /// <summary>
    /// Validates the Invoke/Capture pair: both individually valid and not identical.
    /// </summary>
    public static bool TryValidatePair(HotkeyBinding invokePicker, HotkeyBinding quickCapture, out string? error)
    {
        if (!TryValidate(invokePicker, out error) || !TryValidate(quickCapture, out error))
        {
            return false;
        }

        if (invokePicker == quickCapture)
        {
            error = $"\"{invokePicker}\" is assigned to both actions. Choose a distinct combination for each.";
            return false;
        }

        error = null;
        return true;
    }
}
