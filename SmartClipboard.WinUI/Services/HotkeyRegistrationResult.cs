namespace SmartClipboard.WinUI.Services;

public enum HotkeyRegistrationStatus
{
    Success,

    /// <summary>The shortcut is already claimed by another process or the OS.</summary>
    Conflict,

    /// <summary>The binding is invalid (no modifier, unknown key) or failed to register.</summary>
    Invalid,
}

/// <summary>Structured outcome of a hotkey register/rebind operation (never throws on conflicts).</summary>
public sealed record HotkeyRegistrationResult(HotkeyRegistrationStatus Status, string? Error = null)
{
    public bool IsSuccess => Status == HotkeyRegistrationStatus.Success;

    public static HotkeyRegistrationResult Success { get; } = new(HotkeyRegistrationStatus.Success);
}

/// <summary>Well-known SmartClipboard hotkey actions.</summary>
public enum HotkeyAction
{
    InvokePicker = 1,
    QuickCapture = 2,
}
