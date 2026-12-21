namespace SmartClipboard.Core.Variables;

/// <summary>
/// Base class for the typed tokens emitted by <see cref="VariableScanner"/>.
/// <see cref="Start"/> and <see cref="Length"/> locate the token in the scanned
/// source text; <see cref="Text"/> is the literal output text (for escaped
/// tokens the backslash is already removed).
/// </summary>
public abstract class TemplateToken
{
    protected TemplateToken(int start, int length, string text)
    {
        Start = start;
        Length = length;
        Text = text;
    }

    /// <summary>Zero-based index where the token starts in the scanned text.</summary>
    public int Start { get; }

    /// <summary>Number of source characters the token spans.</summary>
    public int Length { get; }

    /// <summary>Source text of the token, with any escape backslash removed.</summary>
    public string Text { get; }
}

/// <summary>Plain text passed through unchanged.</summary>
public sealed class LiteralToken : TemplateToken
{
    public LiteralToken(int start, int length, string text)
        : base(start, length, text)
    {
    }
}

/// <summary>A <c>{{$Name}}</c> Template Variable; <see cref="Name"/> is trimmed and canonical.</summary>
public sealed class VariableToken : TemplateToken
{
    public VariableToken(int start, int length, string rawText, string name)
        : base(start, length, rawText)
    {
        Name = name;
    }

    public string Name { get; }
}

/// <summary>
/// A <c>{{@date}}</c>, <c>{{@time}}</c> (optionally with a <c>:format</c> suffix),
/// or <c>{{@clipboard}}</c> System Macro.
/// </summary>
public sealed class MacroToken : TemplateToken
{
    public MacroToken(int start, int length, string rawText, string macro, string? format)
        : base(start, length, rawText)
    {
        Macro = macro;
        Format = format;
    }

    /// <summary>Canonical lower-case macro name: <c>date</c>, <c>time</c>, or <c>clipboard</c>.</summary>
    public string Macro { get; }

    /// <summary>Optional <c>.NET</c> format suffix for date/time macros.</summary>
    public string? Format { get; }

    /// <summary>Snapshot key identifying this macro invocation (name + optional format).</summary>
    public string Key => Format is null ? Macro : Macro + ":" + Format;
}
