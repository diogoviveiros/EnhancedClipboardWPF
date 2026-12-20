using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using SmartClipboard.Core;

namespace SmartClipboard.WinUI.Controls;

/// <summary>
/// Settings control for live hotkey capture: click to arm, press a modifier+key
/// chord, and the control reports the resulting <see cref="HotkeyBinding"/>.
/// Escape cancels capture.
/// </summary>
public sealed class HotkeyCaptureControl : Button
{
    private bool _capturing;

    /// <summary>Raised when the user finishes capturing a chord.</summary>
    public event Action<HotkeyBinding>? BindingCaptured;

    /// <summary>Raised when the user cancels capture with Escape.</summary>
    public event Action? CaptureCancelled;

    public HotkeyCaptureControl()
    {
        MinWidth = 140;
        UpdateContent(null);
        Click += (_, _) => BeginCapture();
    }

    /// <summary>Displays the given binding (call after the host accepts a capture).</summary>
    public void SetBinding(HotkeyBinding binding) => UpdateContent(binding);

    public void BeginCapture()
    {
        _capturing = true;
        UpdateContent(null);
        Focus(Microsoft.UI.Xaml.FocusState.Keyboard);
    }

    private void UpdateContent(HotkeyBinding? binding) =>
        Content = _capturing ? "Press keys… (Esc to cancel)" : binding?.ToString() ?? "Set shortcut";

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (!_capturing)
        {
            base.OnKeyDown(e);
            return;
        }

        e.Handled = true;

        if (e.Key == VirtualKey.Escape)
        {
            _capturing = false;
            UpdateContent(null);
            CaptureCancelled?.Invoke();
            return;
        }

        var modifiers = MapModifiers(e.Modifiers);
        var keyName = KeyName(e.Key);
        if (modifiers == HotkeyModifiers.None || keyName is null)
        {
            return; // still waiting for the actual key of the chord
        }

        _capturing = false;
        var binding = new HotkeyBinding(modifiers, keyName);
        UpdateContent(binding);
        BindingCaptured?.Invoke(binding);
    }

    private static HotkeyModifiers MapModifiers(InputKeyboardModifiers modifiers)
    {
        var result = HotkeyModifiers.None;
        if (modifiers.HasFlag(InputKeyboardModifiers.AltKey)) result |= HotkeyModifiers.Alt;
        if (modifiers.HasFlag(InputKeyboardModifiers.ControlKey)) result |= HotkeyModifiers.Control;
        if (modifiers.HasFlag(InputKeyboardModifiers.ShiftKey)) result |= HotkeyModifiers.Shift;
        if (modifiers.HasFlag(InputKeyboardModifiers.WindowsKey)) result |= HotkeyModifiers.Win;
        return result;
    }

    /// <summary>Maps a physical key to a binding key name, or null for modifier keys.</summary>
    private static string? KeyName(VirtualKey key) => key switch
    {
        VirtualKey.None or
        VirtualKey.LeftWindows or VirtualKey.RightWindows or
        VirtualKey.Menu or VirtualKey.LeftMenu or VirtualKey.RightMenu or
        VirtualKey.Control or VirtualKey.LeftControl or VirtualKey.RightControl or
        VirtualKey.Shift or VirtualKey.LeftShift or VirtualKey.RightShift => null,
        VirtualKey.Number0 => "0",
        VirtualKey.Number1 => "1",
        VirtualKey.Number2 => "2",
        VirtualKey.Number3 => "3",
        VirtualKey.Number4 => "4",
        VirtualKey.Number5 => "5",
        VirtualKey.Number6 => "6",
        VirtualKey.Number7 => "7",
        VirtualKey.Number8 => "8",
        VirtualKey.Number9 => "9",
        _ => key.ToString().ToUpperInvariant(), // A-Z, F1-F24, etc.
    };
}
