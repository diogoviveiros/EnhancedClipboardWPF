using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using SmartClipboard.Core;
using SmartClipboard.WinUI.Controls;
using SmartClipboard.WinUI.Services;
using Windows.Graphics;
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

        // Data/Migration entry points are placeholders until storage-migration-and-sharing lands.
        ExportButton.Click += (_, _) => { /* TODO: template pack export (storage-migration-and-sharing) */ };
        ImportButton.Click += (_, _) => { /* TODO: template pack import (storage-migration-and-sharing) */ };
        MigrateButton.Click += (_, _) => { /* TODO: legacy WPF migration (storage-migration-and-sharing) */ };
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
}
