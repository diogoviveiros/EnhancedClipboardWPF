using System.Text;
using System.Text.RegularExpressions;

namespace SmartClipboard.Core.Html;

/// <summary>
/// Builds and parses Windows <c>CF_HTML</c> (Version 0.9) clipboard payloads with
/// UTF-8 <b>byte-accurate</b> header offsets, fixing the legacy WPF pipeline that
/// sliced on fragile <c>&lt;html</c>/<c>&lt;HTML</c> substrings and crashed when
/// handed plain text. Offsets count bytes, not UTF-16 characters, so multi-byte
/// emoji and accented text never shift the fragment boundaries.
/// </summary>
public static partial class CfHtmlFormatter
{
    public const string VersionLine = "Version:0.9";
    public const string FragmentStartMarker = "<!--StartFragment-->";
    public const string FragmentEndMarker = "<!--EndFragment-->";

    private const string HtmlPrefix = "<html><body>" + FragmentStartMarker;
    private const string HtmlSuffix = FragmentEndMarker + "</body></html>";

    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    /// <summary>
    /// Header length is constant because every offset is zero-padded to 8 digits,
    /// so the offsets can be computed before the real values are formatted in.
    /// </summary>
    private static readonly int HeaderByteLength = Utf8NoBom.GetByteCount(BuildHeader(0, 0, 0));

    /// <summary>
    /// Wraps an HTML fragment (or plain text, which is simply escaped-free passthrough)
    /// into a full Version 0.9 CF_HTML document. Input that already carries a CF_HTML
    /// header is unwrapped first, making the operation idempotent.
    /// </summary>
    public static string WrapFragment(string? htmlFragment)
    {
        var fragment = htmlFragment ?? string.Empty;
        if (IsCfHtml(fragment))
        {
            fragment = ExtractFragment(fragment);
        }

        var prefixBytes = Utf8NoBom.GetByteCount(HtmlPrefix);
        var fragmentBytes = Utf8NoBom.GetByteCount(fragment);
        var suffixBytes = Utf8NoBom.GetByteCount(HtmlSuffix);

        var startFragment = HeaderByteLength + prefixBytes;
        var endFragment = startFragment + fragmentBytes;
        var endHtml = endFragment + suffixBytes;

        return BuildHeader(endHtml, startFragment, endFragment) + HtmlPrefix + fragment + HtmlSuffix;
    }

    /// <summary>
    /// Extracts the payload fragment from a CF_HTML string: the text between
    /// <c>&lt;!--StartFragment--&gt;</c> and <c>&lt;!--EndFragment--&gt;</c>, falling
    /// back to the <c>&lt;body&gt;</c> content, then to the input itself. Plain text
    /// and <c>null</c> inputs pass through without throwing.
    /// </summary>
    public static string ExtractFragment(string? cfHtml)
    {
        if (string.IsNullOrEmpty(cfHtml))
        {
            return cfHtml ?? string.Empty;
        }

        var start = cfHtml.IndexOf(FragmentStartMarker, StringComparison.OrdinalIgnoreCase);
        var end = cfHtml.IndexOf(FragmentEndMarker, StringComparison.OrdinalIgnoreCase);
        if (start >= 0 && end > start)
        {
            return cfHtml.Substring(start + FragmentStartMarker.Length, end - start - FragmentStartMarker.Length);
        }

        var body = BodyRegex().Match(cfHtml);
        return body.Success ? body.Groups[1].Value : cfHtml;
    }

    /// <summary>Whether the payload looks like a CF_HTML document (Version header + StartHTML offset).</summary>
    public static bool IsCfHtml(string? value) =>
        !string.IsNullOrEmpty(value)
        && value.StartsWith("Version:", StringComparison.OrdinalIgnoreCase)
        && value.Contains("StartHTML:", StringComparison.OrdinalIgnoreCase);

    private static string BuildHeader(int endHtml, int startFragment, int endFragment) =>
        $"{VersionLine}\r\n" +
        $"StartHTML:{0:D8}\r\n" +
        $"EndHTML:{endHtml:D8}\r\n" +
        $"StartFragment:{startFragment:D8}\r\n" +
        $"EndFragment:{endFragment:D8}\r\n";

    [GeneratedRegex(@"<body[^>]*>(.*)</body>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex BodyRegex();
}
