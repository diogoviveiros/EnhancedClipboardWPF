namespace SmartClipboard.Core.Tests;

public sealed class SettingsStoreTests : TempDirectoryTestBase
{
    [Fact]
    public void Defaults_MatchSpecifiedBehavior()
    {
        var settings = AppSettings.Default;

        Assert.Equal(new HotkeyBinding(HotkeyModifiers.Win | HotkeyModifiers.Alt, "V"), settings.InvokePickerHotkey);
        Assert.Equal(new HotkeyBinding(HotkeyModifiers.Win | HotkeyModifiers.Alt, "C"), settings.QuickCaptureHotkey);
        Assert.Equal(PickerAnchorMode.CaretWithCursorFallback, settings.PickerAnchorMode);
        Assert.True(settings.ClipboardPreservationEnabled);
        Assert.Equal(450, settings.ClipboardRestoreDelayMs);
        Assert.False(settings.RunAtStartup);
    }

    [Fact]
    public void Load_MissingFile_ReturnsDefaults()
    {
        var store = new SettingsStore(TempFilePath());

        var settings = store.Load();

        Assert.Equal(AppSettings.Default, settings);
        Assert.False(File.Exists(TempFilePath()));
    }

    [Fact]
    public void Save_ThenLoad_RoundTripsAllValues()
    {
        var store = new SettingsStore(TempFilePath());
        var expected = new AppSettings
        {
            InvokePickerHotkey = new HotkeyBinding(HotkeyModifiers.Control | HotkeyModifiers.Alt, "K"),
            QuickCaptureHotkey = new HotkeyBinding(HotkeyModifiers.Win | HotkeyModifiers.Shift, "F7"),
            RunAtStartup = true,
            PickerAnchorMode = PickerAnchorMode.ActiveMonitorCenter,
            ClipboardPreservationEnabled = false,
            ClipboardRestoreDelayMs = 900,
        };

        store.Save(expected);
        var actual = store.Load();

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Save_IsAtomic_OverwritesPreviousAndLeavesNoTempFiles()
    {
        var store = new SettingsStore(TempFilePath());
        var first = AppSettings.Default with { ClipboardRestoreDelayMs = 100 };
        var second = AppSettings.Default with { ClipboardRestoreDelayMs = 250 };

        store.Save(first);
        store.Save(second);

        Assert.Equal(second, store.Load());
        Assert.Empty(Directory.GetFiles(TempDirectory, "*.tmp"));
    }

    [Fact]
    public void Save_CreatesMissingDirectory()
    {
        var path = Path.Combine(TempDirectory, "nested", "dir", "settings.json");
        var store = new SettingsStore(path);

        store.Save(AppSettings.Default);

        Assert.True(File.Exists(path));
    }

    [Fact]
    public void Load_CorruptJson_BackupsFileAndReturnsDefaults()
    {
        var path = TempFilePath();
        File.WriteAllText(path, "{ this is not valid json !!!");

        var settings = new SettingsStore(path).Load();

        Assert.Equal(AppSettings.Default, settings);
        Assert.Single(Directory.GetFiles(TempDirectory, "settings.json.corrupt.*"));
    }

    [Fact]
    public void Load_InvalidHotkeyString_TreatedAsCorruptAndBackedUp()
    {
        var path = TempFilePath();
        File.WriteAllText(path, """{ "InvokePickerHotkey": "not+a+binding!!" }""");

        var settings = new SettingsStore(path).Load();

        Assert.Equal(AppSettings.Default, settings);
        Assert.Single(Directory.GetFiles(TempDirectory, "settings.json.corrupt.*"));
    }

    [Fact]
    public void Load_PartialJson_KeepsDefaultsForMissingProperties()
    {
        var path = TempFilePath();
        File.WriteAllText(path, """{ "ClipboardRestoreDelayMs": 750 }""");

        var settings = new SettingsStore(path).Load();

        Assert.Equal(750, settings.ClipboardRestoreDelayMs);
        Assert.Equal(AppSettings.Default.InvokePickerHotkey, settings.InvokePickerHotkey);
    }
}
