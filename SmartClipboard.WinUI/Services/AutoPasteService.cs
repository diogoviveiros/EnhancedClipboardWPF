using SmartClipboard.Core;
using SmartClipboard.Core.Templates;
using SmartClipboard.Core.Variables;
using Windows.ApplicationModel.DataTransfer;

namespace SmartClipboard.WinUI.Services;

/// <summary>
/// Full auto-paste pipeline invoked by the Template Picker / Fill Variables View:
/// snapshot the prior clipboard, write the multi-format payload
/// (<c>CF_HTML</c> + plain-text fallback, or plain text only for Plain Text
/// templates and <c>Shift + Enter</c>) excluded from Windows Clipboard History,
/// return focus to the recorded target window, inject <c>Ctrl + V</c>, and
/// schedule the delayed clipboard restoration.
/// </summary>
public sealed class AutoPasteService : IPasteExecutor
{
    private readonly IWin32InputService _input;
    private readonly IClipboardSnapshotService _snapshots;
    private readonly SettingsStore _settings;

    public AutoPasteService(IWin32InputService input, IClipboardSnapshotService snapshots, SettingsStore settings)
    {
        _input = input;
        _snapshots = snapshots;
        _settings = settings;
    }

    public async Task PasteAsync(
        nint targetHwnd,
        TemplateRecord template,
        SubstitutionResult resolved,
        bool forcePlainText,
        CancellationToken cancellationToken = default)
    {
        var settings = _settings.Load();
        var prior = settings.ClipboardPreservationEnabled ? _snapshots.Capture() : null;

        var package = new DataPackage { RequestedOperation = DataPackageOperation.Copy };
        var useHtml = !forcePlainText
            && template.PasteMode == PasteMode.RichTextHtml
            && !string.IsNullOrEmpty(resolved.ResolvedHtml);
        if (useHtml)
        {
            // Properly framed CF_HTML (byte-accurate offsets + fragment markers) for
            // Outlook/Teams/Word, with the plain-text fallback for terminals below.
            package.SetHtmlFormat(HtmlFormatHelper.CreateHtmlFormat(resolved.ResolvedHtml));
        }

        package.SetText(resolved.ResolvedPlainText);
        Clipboard.SetContentWithOptions(
            package,
            new ClipboardContentOptions { IsAllowedInHistory = false, IsRoamable = false });
        Clipboard.Flush(); // commit before the target app reads it

        await _input.SendPasteAsync(targetHwnd, cancellationToken).ConfigureAwait(false);

        // Delayed restore keeps the template on the clipboard long enough for slow
        // Electron/Office consumers to read it, then gives the user's item back.
        _snapshots.ScheduleRestore(prior);
    }
}
