namespace SmartClipboard.Core;

/// <summary>
/// Template Picker anchor mode (see template-picker-flyout design).
/// </summary>
public enum PickerAnchorMode
{
    /// <summary>Anchor at the UIA/Win32 caret, falling back to the mouse cursor. Default.</summary>
    CaretWithCursorFallback,

    /// <summary>Always anchor at the mouse cursor.</summary>
    AlwaysCursor,

    /// <summary>Center on the active monitor's work area.</summary>
    ActiveMonitorCenter,
}
