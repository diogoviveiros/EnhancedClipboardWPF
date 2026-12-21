using SmartClipboard.Core.Variables;

namespace SmartClipboard.Core.Tests;

/// <summary>Deterministic clock pinned to UTC so local-time macro output is stable.</summary>
internal sealed class FixedTimeProvider : TimeProvider
{
    private readonly DateTimeOffset _utcNow;

    public FixedTimeProvider(DateTimeOffset utcNow)
    {
        _utcNow = utcNow;
    }

    public override DateTimeOffset GetUtcNow() => _utcNow;

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}

/// <summary>Clock that advances one minute per read, exposing macro-snapshot drift.</summary>
internal sealed class DriftingTimeProvider : TimeProvider
{
    private DateTimeOffset _utcNow;

    public DriftingTimeProvider(DateTimeOffset start)
    {
        _utcNow = start;
    }

    public override DateTimeOffset GetUtcNow()
    {
        var current = _utcNow;
        _utcNow = _utcNow.AddMinutes(1);
        return current;
    }

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}

internal sealed class FixedClipboardTextProvider : IClipboardTextProvider
{
    public FixedClipboardTextProvider(string text)
    {
        Text = text;
    }

    public string Text { get; }

    public int Calls { get; private set; }

    public string GetPlainText()
    {
        Calls++;
        return Text;
    }
}
