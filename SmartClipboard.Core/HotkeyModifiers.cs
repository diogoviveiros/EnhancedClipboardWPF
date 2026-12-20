namespace SmartClipboard.Core;

/// <summary>
/// Win32-style modifier flags for global hotkey bindings (mirrors
/// <c>MOD_ALT</c> / <c>MOD_CONTROL</c> / <c>MOD_SHIFT</c> / <c>MOD_WIN</c>).
/// </summary>
[Flags]
public enum HotkeyModifiers
{
    None = 0,
    Alt = 0x01,
    Control = 0x02,
    Shift = 0x04,
    Win = 0x08,
}
