using System.Text.RegularExpressions;
using AngleSharp.Html.Parser;
using SmartClipboard.Core.Templates;

namespace SmartClipboard.Core.Html;

/// <summary>
/// How a captured clipboard payload should be stored: paste mode, cleaned bodies,
/// and an auto-generated short title.
/// </summary>
/// <param name="Mode"><see cref="PasteMode.RichTextHtml"/> when HTML was present, otherwise plain text.</param>
/// <param name="Html">Sanitization-ready HTML fragment (empty for plain-text captures).</param>
/// <param name="PlainText">Plain-text flavor, derived from the HTML when only HTML was captured.</param>
/// <param name="Title">Clean ~40-character title from the first non-empty line.</param>
public sealed record CaptureClassification(PasteMode Mode, string Html, string PlainText, string Title);

/// <summary>
/// Classifies Quick-Capture payloads: HTML present means a Rich Text template,
/// otherwise Plain Text / Code, and derives a tidy title from the first non-empty
/// line of text (whitespace-only leading lines skipped, long lines truncated at a
/// word boundary to ~40 characters).
/// </summary>
public sealed partial class CaptureClassificationService
{
    /// <summary>Target title length; truncation may add a single ellipsis character.</summary>
    public const int MaxTitleLength = 40;

    public CaptureClassification Classify(string? html, string? plainText)
    {
        var hasHtml = !string.IsNullOrWhiteSpace(html);
        var text = (plainText ?? string.Empty).Trim();
        if (text.Length == 0 && hasHtml)
        {
            text = HtmlToPlainText(html!);
        }

        return new CaptureClassification(
            hasHtml ? PasteMode.RichTextHtml : PasteMode.PlainTextCode,
            hasHtml ? html!.Trim() : string.Empty,
            text,
            GenerateTitle(text));
    }

    /// <summary>
    /// Builds a title from the first non-empty line: leading whitespace-only lines
    /// are skipped, runs of spaces/tabs collapse, and lines longer than
    /// <see cref="MaxTitleLength"/> are cut at the last word boundary (or hard-cut
    /// for one long unbroken token) with a trailing ellipsis.
    /// </summary>
    public static string GenerateTitle(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var line = text
            .Replace("\r", string.Empty)
            .Split('\n')
            .Select(l => InlineWhitespaceRegex().Replace(l.Trim(), " "))
            .FirstOrDefault(l => l.Length > 0);

        if (line is null || line.Length <= MaxTitleLength)
        {
            return line ?? string.Empty;
        }

        var cut = line[..MaxTitleLength];
        var lastSpace = cut.LastIndexOf(' ');
        if (lastSpace >= MaxTitleLength / 2)
        {
            cut = cut[..lastSpace];
        }

        return cut.TrimEnd() + "…";
    }

    /// <summary>
    /// Converts HTML to readable plain text: block boundaries (<c>&lt;br&gt;</c>,
    /// closing <c>p/div/li/tr/h1-h6</c> …) become newlines, tags are stripped, and
    /// entities are decoded via the shared AngleSharp parser.
    /// </summary>
    public static string HtmlToPlainText(string html)
    {
        var withBreaks = BlockBoundaryRegex().Replace(html, "\n");
        var nodes = new HtmlParser().ParseFragment(withBreaks, null!);
        var text = string.Concat(nodes.Select(n => n.TextContent));

        return string.Join(
            "\n",
            text.Replace("\r", string.Empty)
                .Split('\n')
                .Select(l => InlineWhitespaceRegex().Replace(l.Trim(), " "))
                .Where(l => l.Length > 0));
    }

    [GeneratedRegex(@"[ \t]+")]
    private static partial Regex InlineWhitespaceRegex();

    [GeneratedRegex(
        @"<br\s*/?>|</(?:p|div|li|ul|ol|table|tr|h[1-6]|blockquote|pre|section|article)>",
        RegexOptions.IgnoreCase)]
    private static partial Regex BlockBoundaryRegex();
}
