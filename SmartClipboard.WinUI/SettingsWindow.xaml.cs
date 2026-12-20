using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using SmartClipboard.Core;
using SmartClipboard.Core.Html;
using SmartClipboard.Core.Migration;
using SmartClipboard.Core.Packs;
using SmartClipboard.Core.Templates;
using SmartClipboard.WinUI.Controls;
using SmartClipboard.WinUI.Dialogs;
using SmartClipboard.WinUI.Services;
using Windows.Graphics;
using Windows.Storage;
using Windows.Storage.Pickers;
using WinUIEx;

namespace SmartClipboard.WinUI;

/// <summary>
/// Single-instance Mica Settings window. All changes persist immediately through
/// <see cref="SettingsStore"/>; hotkey changes re-register live via
/// <see cref="GlobalHotkeyService"/>. Uses <c>ThemeResource</c> tokens only, so it
/// follows Windows Light/Dark/High Contrast themes dynamically.
/// </summary>
public sealed partial class SettingsWindow : WindowEx
{
    private static SettingsWindow? _current;

    private readonly SettingsStore _store;
    private readonly GlobalHotkeyService _hotkeys;
    private readonly StartupTaskService _startup;
    private readonly ITemplateRepository _repository;
    private readonly TemplatePackService _packService;
    private AppSettings _settings;
    private bool _loading;

    public static void OpenOrCreate(IServiceProvider services)
    {
        if (_current is not null)
        {
            _current.Activate();
            return;
        }

        _current = new SettingsWindow(services);
        _current.Closed += (_, _) => _current = null;
        _current.Activate();
    }

    public static void CloseIfOpen() => _current?.Close();

    public SettingsWindow(IServiceProvider services)
    {
        InitializeComponent();

        _store = services.GetRequiredService<SettingsStore>();
        _hotkeys = services.GetRequiredService<GlobalHotkeyService>();
        _startup = services.GetRequiredService<StartupTaskService>();
        _repository = services.GetRequiredService<ITemplateRepository>();
        _packService = new TemplatePackService(_repository, services.GetRequiredService<HtmlSanitizationService>());
        _settings = _store.Load();

        Title = "SmartClipboard Settings";
        SystemBackdrop = new MicaBackdrop();
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);
        AppWindow.Resize(new SizeInt32(760, 640));

        PopulateAnchorModes();
        LoadValues();

        StartupToggle.Toggled += OnStartupToggled;
        InvokePickerCapture.BindingCaptured += binding => OnHotkeyCaptured(HotkeyAction.InvokePicker, binding, InvokePickerCapture);
        InvokePickerCapture.CaptureCancelled += () => InvokePickerCapture.SetBinding(_settings.InvokePickerHotkey);
        QuickCaptureCapture.BindingCaptured += binding => OnHotkeyCaptured(HotkeyAction.QuickCapture, binding, QuickCaptureCapture);
        QuickCaptureCapture.CaptureCancelled += () => QuickCaptureCapture.SetBinding(_settings.QuickCaptureHotkey);
        AnchorModeCombo.SelectionChanged += OnAnchorModeChanged;
        PreservationToggle.Toggled += OnPreservationToggled;
        RestoreDelayBox.ValueChanged += OnRestoreDelayChanged;

        ExportButton.Click += OnExportClick;
        ImportButton.Click += OnImportClick;
        MigrateButton.Click += OnMigrateClick;
    }

    private void PopulateAnchorModes()
    {
        var modes = new (PickerAnchorMode Mode, string Label)[]
        {
            (PickerAnchorMode.CaretWithCursorFallback, "Caret (cursor fallback)"),
            (PickerAnchorMode.AlwaysCursor, "Always at cursor"),
            (PickerAnchorMode.ActiveMonitorCenter, "Active monitor center"),
        };
        foreach (var (mode, label) in modes)
        {
            AnchorModeCombo.Items.Add(new ComboBoxItem { Content = label, Tag = mode });
        }
    }

    private void LoadValues()
    {
        _loading = true;

        StartupToggle.IsOn = _startup.IsEnabled(out _);
        InvokePickerCapture.SetBinding(_settings.InvokePickerHotkey);
        QuickCaptureCapture.SetBinding(_settings.QuickCaptureHotkey);
        AnchorModeCombo.SelectedIndex = Array.FindIndex(
            Enum.GetValues<PickerAnchorMode>(), m => m == _settings.PickerAnchorMode);
        PreservationToggle.IsOn = _settings.ClipboardPreservationEnabled;
        RestoreDelayBox.Value = _settings.ClipboardRestoreDelayMs;

        _loading = false;
    }

    private void OnStartupToggled(object sender, RoutedEventArgs e)
    {
        if (_loading)
        {
            return;
        }

        var enabled = StartupToggle.IsOn;
        if (!_startup.TrySetEnabled(enabled, out var error))
        {
            _loading = true;
            StartupToggle.IsOn = !enabled; // revert UI on policy/permission failure
            _loading = false;
            ShowError($"Could not change login startup: {error}");
            return;
        }

        Save(_settings with { RunAtStartup = enabled });
    }

    private void OnHotkeyCaptured(HotkeyAction action, HotkeyBinding binding, HotkeyCaptureControl control)
    {
        var invoke = action == HotkeyAction.InvokePicker ? binding : _settings.InvokePickerHotkey;
        var capture = action == HotkeyAction.QuickCapture ? binding : _settings.QuickCaptureHotkey;

        if (!HotkeyValidator.TryValidatePair(invoke, capture, out var validationError))
        {
            control.SetBinding(action == HotkeyAction.InvokePicker ? _settings.InvokePickerHotkey : _settings.QuickCaptureHotkey);
            ShowError(validationError);
            return;
        }

        var previous = action == HotkeyAction.InvokePicker ? _settings.InvokePickerHotkey : _settings.QuickCaptureHotkey;
        var result = _hotkeys.Rebind(action, binding, fallback: previous);
        if (!result.IsSuccess)
        {
            control.SetBinding(previous);
            ShowError(result.Error ?? "Could not register the hotkey.");
            return;
        }

        Save(_settings with
        {
            InvokePickerHotkey = invoke,
            QuickCaptureHotkey = capture,
        });
    }

    private void OnAnchorModeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || AnchorModeCombo.SelectedItem is not ComboBoxItem { Tag: PickerAnchorMode mode })
        {
            return;
        }

        Save(_settings with { PickerAnchorMode = mode });
    }

    private void OnPreservationToggled(object sender, RoutedEventArgs e)
    {
        if (_loading)
        {
            return;
        }

        Save(_settings with { ClipboardPreservationEnabled = PreservationToggle.IsOn });
    }

    private void OnRestoreDelayChanged(NumberBox sender, NumberBoxValueChangedEventArgs args)
    {
        if (_loading || double.IsNaN(args.NewValue))
        {
            return;
        }

        Save(_settings with { ClipboardRestoreDelayMs = (int)args.NewValue });
    }

    private void Save(AppSettings settings)
    {
        _settings = settings;
        _store.Save(settings);
    }

    private void ShowError(string message)
    {
        ErrorBanner.Message = message;
        ErrorBanner.IsOpen = true;
    }

    private void ShowStatus(string message)
    {
        StatusBanner.Message = message;
        StatusBanner.IsOpen = true;
    }

    private XamlRoot? DialogRoot => (Content as FrameworkElement)?.XamlRoot;

    /// <summary>
    /// Export flow: filter dialog (All / By Tag / Selection), save picker, then
    /// a versioned <c>.sctemplates.json</c> write through <see cref="TemplatePackService"/>.
    /// </summary>
    private async void OnExportClick(object sender, RoutedEventArgs e)
    {
        ErrorBanner.IsOpen = false;
        StatusBanner.IsOpen = false;

        var summaries = await _repository.GetSummariesAsync();
        if (summaries.Count == 0)
        {
            ShowError("There are no templates to export yet.");
            return;
        }

        var filterDialog = new ExportPackDialog(summaries) { XamlRoot = DialogRoot };
        if (await filterDialog.ShowAsync() != ContentDialogResult.Primary || filterDialog.Filter is null)
        {
            return;
        }

        var picker = new FileSavePicker
        {
            SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
            SuggestedFileName = "templates.sctemplates",
        };
        WinRT.Interop.InitializeWithWindow.Initialize(picker, this.GetWindowHandle());
        picker.FileTypeChoices.Add("SmartClipboard template pack", new List<string> { ".json" });

        var file = await picker.PickSaveFileAsync();
        if (file is null)
        {
            return;
        }

        try
        {
            await _packService.ExportAsync(file.Path, filterDialog.Filter);
            ShowStatus($"Template pack exported to {file.Path}");
        }
        catch (Exception ex)
        {
            ShowError($"Export failed: {ex.Message}");
        }
    }

    /// <summary>
    /// Import flow: open picker, parse/validate the pack (clear error dialog on
    /// malformed or unsupported files), preview checklist + duplicate policy
    /// dialog, then a single transactional import.
    /// </summary>
    private async void OnImportClick(object sender, RoutedEventArgs e)
    {
        ErrorBanner.IsOpen = false;
        StatusBanner.IsOpen = false;

        var picker = new FileOpenPicker { SuggestedStartLocation = PickerLocationId.DocumentsLibrary };
        WinRT.Interop.InitializeWithWindow.Initialize(picker, this.GetWindowHandle());
        picker.FileTypeFilter.Add(".json");

        var file = await picker.PickSingleFileAsync();
        if (file is null)
        {
            return;
        }

        TemplatePack pack;
        try
        {
            pack = _packService.Load(file.Path);
        }
        catch (TemplatePackException ex)
        {
            await ShowMessageDialogAsync("Import template pack", ex.Message);
            return;
        }
        catch (Exception ex)
        {
            await ShowMessageDialogAsync("Import template pack", $"The file could not be read: {ex.Message}");
            return;
        }

        var importDialog = new ImportPackDialog(pack) { XamlRoot = DialogRoot };
        if (await importDialog.ShowAsync() != ContentDialogResult.Primary)
        {
            return;
        }

        try
        {
            var result = await _packService.ImportAsync(pack, importDialog.Policy, importDialog.SelectedIds);
            ShowStatus($"Imported {result.Imported} template(s), skipped {result.Skipped}.");
        }
        catch (Exception ex)
        {
            ShowError($"Import failed: {ex.Message}");
        }
    }

    /// <summary>
    /// Legacy migration flow: pick an <c>EnhancedClipboardWPF</c>
    /// <c>ClipboardItems.json</c>, convert it through <see cref="LegacyWpfMigrator"/>,
    /// persist the templates, and show the imported/skipped summary.
    /// </summary>
    private async void OnMigrateClick(object sender, RoutedEventArgs e)
    {
        ErrorBanner.IsOpen = false;
        StatusBanner.IsOpen = false;

        var picker = new FileOpenPicker { SuggestedStartLocation = PickerLocationId.DocumentsLibrary };
        WinRT.Interop.InitializeWithWindow.Initialize(picker, this.GetWindowHandle());
        picker.FileTypeFilter.Add(".json");

        var file = await picker.PickSingleFileAsync();
        if (file is null)
        {
            return;
        }

        IReadOnlyList<TemplateRecord> templates;
        LegacyMigrationReport report;
        try
        {
            (templates, report) = new LegacyWpfMigrator().MigrateFile(file.Path);
        }
        catch (LegacyMigrationException ex)
        {
            await ShowMessageDialogAsync("Import legacy ClipboardItems.json", ex.Message);
            return;
        }
        catch (Exception ex)
        {
            await ShowMessageDialogAsync("Import legacy ClipboardItems.json", $"The file could not be read: {ex.Message}");
            return;
        }

        try
        {
            await _repository.UpsertManyAsync(templates);
        }
        catch (Exception ex)
        {
            ShowError($"Migration failed: {ex.Message}");
            return;
        }

        var summary = $"Imported {report.Imported} template(s), skipped {report.Skipped}.";
        if (report.InlinedImages > 0)
        {
            summary += $"\n{report.InlinedImages} local image(s) embedded as base64.";
        }

        if (report.MissingImages > 0)
        {
            summary += $"\n{report.MissingImages} local image(s) could not be read and were left as-is.";
        }

        foreach (var warning in report.Warnings)
        {
            summary += $"\n{warning}";
        }

        await ShowMessageDialogAsync("Import legacy ClipboardItems.json", summary);
        if (report.Imported > 0)
        {
            ShowStatus($"Imported {report.Imported} template(s) from the legacy WPF file.");
        }
    }

    private async Task ShowMessageDialogAsync(string title, string message)
    {
        var dialog = new ContentDialog
        {
            Title = title,
            Content = message,
            CloseButtonText = "OK",
            XamlRoot = DialogRoot,
        };
        await dialog.ShowAsync();
    }
}
