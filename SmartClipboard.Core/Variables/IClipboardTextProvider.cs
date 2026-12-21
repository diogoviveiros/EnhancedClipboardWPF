namespace SmartClipboard.Core.Variables;

/// <summary>
/// Supplies the current plain-text clipboard content for the <c>{{@clipboard}}</c>
/// macro. Injected so <c>SmartClipboard.Core</c> stays free of Win32 dependencies
/// and tests stay deterministic.
/// </summary>
public interface IClipboardTextProvider
{
    /// <summary>Current clipboard plain text, or an empty string when the clipboard holds none.</summary>
    string GetPlainText();
}
