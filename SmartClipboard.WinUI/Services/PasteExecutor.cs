using SmartClipboard.Core.Templates;
using SmartClipboard.Core.Variables;

namespace SmartClipboard.WinUI.Services;

/// <summary>
/// Places a resolved template onto the clipboard and pastes it into the app that
/// was foreground when the Picker was invoked.
/// </summary>
public interface IPasteExecutor
{
    Task PasteAsync(
        nint targetHwnd,
        TemplateRecord template,
        SubstitutionResult resolved,
        bool forcePlainText,
        CancellationToken cancellationToken = default);
}
