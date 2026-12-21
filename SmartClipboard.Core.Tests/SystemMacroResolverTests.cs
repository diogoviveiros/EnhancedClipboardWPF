using System.Globalization;
using SmartClipboard.Core.Variables;

namespace SmartClipboard.Core.Tests;

public sealed class SystemMacroResolverTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 12, 20, 14, 34, 5, TimeSpan.Zero);
    private static readonly CultureInfo EnUs = CultureInfo.GetCultureInfo("en-US");

    private static MacroToken Macro(string text) =>
        Assert.IsType<MacroToken>(Assert.Single(VariableScanner.Scan(text)));

    private static MacroToken DateMacro(string format) => Macro("{{@date:" + format + "}}");

    /// <summary>ICU inserts narrow no-break spaces before AM/PM markers; compare with plain spaces.</summary>
    private static string NormalizeSpaces(string value) => value.Replace('\u202f', ' ').Replace('\u00a0', ' ');

    [Fact]
    public void DateAndTime_DefaultToLocaleShortFormats()
    {
        var resolver = new SystemMacroResolver(new FixedTimeProvider(FixedNow), EnUs);

        var snapshot = resolver.CreateSnapshot([Macro("{{@date}}"), Macro("{{@time}}")]);

        Assert.Equal("12/20/2026", snapshot.Resolve(Macro("{{@date}}")));
        Assert.Equal("2:34 PM", NormalizeSpaces(snapshot.Resolve(Macro("{{@time}}"))));
    }

    [Fact]
    public void CustomFormatSuffix_IsApplied()
    {
        var resolver = new SystemMacroResolver(new FixedTimeProvider(FixedNow), EnUs);

        var snapshot = resolver.CreateSnapshot([Macro("{{@date:yyyy-MM-dd}}"), Macro("{{@time:HH:mm}}")]);

        Assert.Equal("2026-12-20", snapshot.Resolve(Macro("{{@date:yyyy-MM-dd}}")));
        Assert.Equal("14:34", snapshot.Resolve(Macro("{{@time:HH:mm}}")));
    }

    [Theory]
    [InlineData("invalid-format-%%%")]
    [InlineData("abc%")]
    public void InvalidFormat_FallsBackToLocaleShortFormatWithoutThrowing(string format)
    {
        var resolver = new SystemMacroResolver(new FixedTimeProvider(FixedNow), EnUs);

        var snapshot = resolver.CreateSnapshot([DateMacro(format)]);

        Assert.Equal("12/20/2026", snapshot.Resolve(DateMacro(format)));
    }

    [Fact]
    public void ClipboardMacro_ReturnsProviderText()
    {
        var clipboard = new FixedClipboardTextProvider("ERR-404");
        var resolver = new SystemMacroResolver(new FixedTimeProvider(FixedNow), EnUs, clipboard);

        var snapshot = resolver.CreateSnapshot([Macro("{{@clipboard}}")]);

        Assert.Equal("ERR-404", snapshot.Resolve(Macro("{{@clipboard}}")));
    }

    [Fact]
    public void EmptyClipboard_ResolvesToEmptyString()
    {
        var resolver = new SystemMacroResolver(
            new FixedTimeProvider(FixedNow), EnUs, new FixedClipboardTextProvider(""));

        var snapshot = resolver.CreateSnapshot([Macro("{{@clipboard}}")]);

        Assert.Equal("", snapshot.Resolve(Macro("{{@clipboard}}")));
    }

    [Fact]
    public void Clipboard_IsFetchedOncePerSnapshot()
    {
        var clipboard = new FixedClipboardTextProvider("once");
        var resolver = new SystemMacroResolver(new FixedTimeProvider(FixedNow), EnUs, clipboard);

        resolver.CreateSnapshot([Macro("{{@clipboard}}"), Macro("{{@clipboard}}"), Macro("{{@clipboard}}")]);

        Assert.Equal(1, clipboard.Calls);
    }

    [Fact]
    public void RepeatedTimeMacros_ShareOneClockReading()
    {
        // The clock advances a full minute per read; every macro in one snapshot
        // must still come from the same instant.
        var resolver = new SystemMacroResolver(new DriftingTimeProvider(FixedNow), EnUs);

        var time = Macro("{{@time:HH:mm}}");
        var dateTime = Macro("{{@date:yyyy-MM-dd HH:mm}}");
        var snapshot = resolver.CreateSnapshot([time, dateTime]);

        Assert.EndsWith(snapshot.Resolve(time), snapshot.Resolve(dateTime));
    }

    [Fact]
    public void DistinctFormats_GetDistinctValues()
    {
        var resolver = new SystemMacroResolver(new FixedTimeProvider(FixedNow), EnUs);

        var snapshot = resolver.CreateSnapshot([Macro("{{@date}}"), Macro("{{@date:yyyy}}")]);

        Assert.Equal("12/20/2026", snapshot.Resolve(Macro("{{@date}}")));
        Assert.Equal("2026", snapshot.Resolve(Macro("{{@date:yyyy}}")));
    }
}
