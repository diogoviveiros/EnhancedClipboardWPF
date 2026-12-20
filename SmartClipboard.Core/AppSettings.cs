namespace SmartClipboard.Core;

/// <summary>
/// User-configurable application preferences persisted to
/// <c>%LocalAppData%\SmartClipboard\settings.json</c>.
/// </summary>
public sealed record AppSettings
{
    /// <summary>Global hotkey that invokes the Template Picker. Defaults to <c>Win + Alt + V</c>.</summary>
    public HotkeyBinding InvokePickerHotkey { get; init; } = new(HotkeyModifiers.Win | HotkeyModifiers.Alt, "V");

    /// <summary>Global hotkey that triggers Quick-Capture. Defaults to <c>Win + Alt + C</c>.</summary>
    public HotkeyBinding QuickCaptureHotkey { get; init; } = new(HotkeyModifiers.Win | HotkeyModifiers.Alt, "C");

    /// <summary>Whether SmartClipboard registers itself for login startup (Task Scheduler, highest privileges).</summary>
    public bool RunAtStartup { get; init; }

    /// <summary>Template Picker anchor mode.</summary>
    public PickerAnchorMode PickerAnchorMode { get; init; } = PickerAnchorMode.CaretWithCursorFallback;

    /// <summary>Clipboard Preservation snapshot/restore toggle (enabled by default).</summary>
    public bool ClipboardPreservationEnabled { get; init; } = true;

    /// <summary>Delay before restoring the preserved clipboard payload.</summary>
    public int ClipboardRestoreDelayMs { get; init; } = 450;

    /// <summary>Fresh defaults used when no settings file exists or the file is corrupt.</summary>
    public static AppSettings Default { get; } = new();
}
