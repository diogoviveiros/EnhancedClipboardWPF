using SmartClipboard.Core.Templates;
using SmartClipboard.Core.Variables;
using Windows.ApplicationModel.DataTransfer;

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

/// <summary>
/// Interim executor: writes the CF_HTML + plain-text (or plain-text-only when
/// forced) payload to the clipboard so the resolved template is immediately
/// pasteable. The full <c>AutoPasteService</c> from the quick-capture-and-clipboard
/// change (task 3.2) replaces this to add clipboard snapshot/restore, foreground
/// focus return, and the <c>SendPasteAsync</c> (Ctrl + V) injection.
/// </summary>
public sealed class ClipboardPasteExecutor : IPasteExecutor
{
    public Task PasteAsync(
        nint targetHwnd,
        TemplateRecord template,
        SubstitutionResult resolved,
        bool forcePlainText,
        CancellationToken cancellationToken = default)
    {
        var package = new DataPackage { RequestedOperation = DataPackageOperation.Copy };
        var useHtml = !forcePlainText
            && template.PasteMode == PasteMode.RichTextHtml
            && !string.IsNullOrEmpty(resolved.ResolvedHtml);
        if (useHtml)
        {
            package.SetHtmlFormat(HtmlFormatHelper.CreateHtmlFormat(resolved.ResolvedHtml));
        }

        package.SetText(resolved.ResolvedPlainText);
        Clipboard.SetContent(package);
        return Task.CompletedTask;
    }
}
