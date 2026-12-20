using System.Text.Json;
using System.Text.RegularExpressions;
using AngleSharp;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using SmartClipboard.Core.Html;
using SmartClipboard.Core.Templates;

namespace SmartClipboard.Core.Migration;

/// <summary>Outcome of a legacy <c>ClipboardItems.json</c> import.</summary>
/// <param name="Imported">Templates successfully converted and ready to persist.</param>
/// <param name="Skipped">File-drop entries, empty bodies, and malformed items left behind.</param>
/// <param name="InlinedImages">Local image files embedded as base64 data URIs.</param>
/// <param name="MissingImages">Local image paths that could not be read (kept as-is).</param>
/// <param name="Warnings">Human-readable notes worth surfacing in the completion dialog.</param>
public sealed record LegacyMigrationReport(
    int Imported,
    int Skipped,
    int InlinedImages,
    int MissingImages,
    IReadOnlyList<string> Warnings);

/// <summary>
/// One-time converter from the legacy <c>EnhancedClipboardWPF</c>
/// <c>ClipboardItems.json</c> format into SmartClipboard <see cref="TemplateRecord"/>s:
/// strips the <c>CF_HTML</c> clipboard framing, rewrites <c>[--&gt;x&lt;--]</c> /
/// <c>[--&gt;x&lt;--]</c> markers into <c>{{$x}}</c>, inlines accessible local
/// images as base64, sanitizes every HTML body, detects plain text mislabeled
/// as RTF, and skips File-drop entries cleanly (ADR-0006).
/// </summary>
public sealed partial class LegacyWpfMigrator
{
    private const string StartFragment = "<!--StartFragment-->";
    private const string EndFragment = "<!--EndFragment-->";

    private static readonly IHtmlParser Parser = new HtmlParser();

    // Legacy WPF wrapped inputs as [-->Name<--]; pasted-through HTML carried the
    // escaped form [--&gt;Name&lt;--] (same pattern the old app matched on).
    [GeneratedRegex(@"\[--&gt;(.+?)&lt;--\]", RegexOptions.Singleline)]
    private static partial Regex EscapedMarkerRegex();

    [GeneratedRegex(@"\[-->(.+?)<--\]", RegexOptions.Singleline)]
    private static partial Regex RawMarkerRegex();

    [GeneratedRegex(@"\{\{\$([^{}]+)\}\}")]
    private static partial Regex VariableTokenRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();

    private readonly HtmlSanitizationService _sanitizer;
    private readonly InlineImageInliner _inliner;

    public LegacyWpfMigrator()
        : this(new HtmlSanitizationService(), new InlineImageInliner())
    {
    }

    public LegacyWpfMigrator(HtmlSanitizationService sanitizer, InlineImageInliner inliner)
    {
        _sanitizer = sanitizer;
        _inliner = inliner;
    }

    public (IReadOnlyList<TemplateRecord> Templates, LegacyMigrationReport Report) MigrateFile(string path)
        => MigrateJson(File.ReadAllText(path));

    public (IReadOnlyList<TemplateRecord> Templates, LegacyMigrationReport Report) MigrateJson(string json)
    {
        var templates = new List<TemplateRecord>();
        var warnings = new List<string>();
        var skipped = 0;
        var inlinedImages = 0;
        var missingImages = 0;

        // The legacy app wrote zero-byte files and literal "null" when empty;
        // both must import as zero items without throwing.
        if (string.IsNullOrWhiteSpace(json) || json.Trim() == "null")
        {
            return (templates, new LegacyMigrationReport(0, 0, 0, 0, warnings));
        }

        List<LegacyClipboardItem?> items;
        try
        {
            items = JsonSerializer.Deserialize<List<LegacyClipboardItem?>>(json, ReadOptions) ?? new();
        }
        catch (JsonException ex)
        {
            throw new LegacyMigrationException($"The file is not a legacy ClipboardItems.json: {ex.Message}", ex);
        }

        var sort = 0;
        foreach (var entry in items)
        {
            var item = entry?.ClipboardItem;
            var body = item?.Body;
            if (string.IsNullOrEmpty(body))
            {
                skipped++;
                continue;
            }
            var index = entry!.Index;

            switch (item!.Type)
            {
                case LegacyContentType.Html:
                {
                    var html = ConvertMarkers(StripCfHtmlFraming(body));
                    var inlined = _inliner.Inline(html);
                    inlinedImages += inlined.InlinedCount;
                    if (inlined.MissingCount > 0)
                    {
                        missingImages += inlined.MissingCount;
                        warnings.Add($"{inlined.MissingCount} local image(s) could not be read and were left as-is.");
                    }

                    var record = NewRecord(sort++);
                    record.PasteMode = PasteMode.RichTextHtml;
                    record.HtmlBody = _sanitizer.Sanitize(inlined.Html);
                    record.PlainTextBody = ExtractPlainText(record.HtmlBody);
                    record.PlainTextPreview = Preview(record.PlainTextBody);
                    record.Variables.AddRange(ExtractVariables(record.HtmlBody));
                    record.Title = DeriveTitle(record.PlainTextBody, index);
                    templates.Add(record);
                    break;
                }

                case LegacyContentType.Rtf when body.TrimStart().StartsWith(@"{\rtf", StringComparison.Ordinal):
                {
                    // Genuine RTF has no v1 rich-text target; keep the raw text
                    // losslessly as plain text instead of dropping the template.
                    warnings.Add("An RTF body was imported as plain text (RTF rendering is out of scope).");
                    templates.Add(NewPlainTextRecord(body, index, sort++));
                    break;
                }

                case LegacyContentType.Rtf:
                case LegacyContentType.Text:
                {
                    // Legacy WPF had a bug marking plain text as RTF without any
                    // RTF header; import both as PlainText after marker rewrite.
                    if (item.Type == LegacyContentType.Rtf)
                    {
                        warnings.Add("A plain-text item was mislabeled as RTF by the legacy app; imported as Plain Text.");
                    }

                    templates.Add(NewPlainTextRecord(body, index, sort++));
                    break;
                }

                default:
                    // File drops (and anything newer) are out of v1 scope (ADR-0006).
                    skipped++;
                    break;
            }
        }

        return (templates, new LegacyMigrationReport(templates.Count, skipped, inlinedImages, missingImages, warnings));
    }

    private static readonly JsonSerializerOptions ReadOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private TemplateRecord NewPlainTextRecord(string body, int index, int sort)
    {
        var text = ConvertMarkers(body);
        var record = NewRecord(sort);
        record.PasteMode = PasteMode.PlainTextCode;
        record.HtmlBody = "";
        record.PlainTextBody = text;
        record.PlainTextPreview = Preview(text);
        record.Variables.AddRange(ExtractVariables(text));
        record.Title = DeriveTitle(text, index);
        return record;
    }

    private static TemplateRecord NewRecord(int sort) => new()
    {
        SortOrder = sort,
        CreatedUtc = DateTimeOffset.UtcNow,
        UpdatedUtc = DateTimeOffset.UtcNow,
    };

    private static string StripCfHtmlFraming(string body)
    {
        var start = body.IndexOf(StartFragment, StringComparison.OrdinalIgnoreCase);
        var end = body.IndexOf(EndFragment, StringComparison.OrdinalIgnoreCase);
        if (start >= 0 && end > start)
        {
            return body[(start + StartFragment.Length)..end];
        }

        // Header-only framing without fragment comments: drop everything before the first tag.
        if (body.TrimStart().StartsWith("Version:0.9", StringComparison.OrdinalIgnoreCase))
        {
            var firstTag = body.IndexOf('<');
            if (firstTag >= 0)
            {
                return body[firstTag..];
            }
        }

        return body;
    }

    private static string ConvertMarkers(string text)
    {
        // A MatchEvaluator avoids the "$" in {{$Name}} being parsed as a regex group reference.
        var converted = EscapedMarkerRegex().Replace(text, m => "{{$" + m.Groups[1].Value + "}}");
        return RawMarkerRegex().Replace(converted, m => "{{$" + m.Groups[1].Value + "}}");
    }

    private static IEnumerable<VariableDefinition> ExtractVariables(string content) =>
        VariableTokenRegex().Matches(content)
            .Select(m => m.Groups[1].Value.Trim())
            .Distinct(StringComparer.Ordinal)
            .Select(name => new VariableDefinition { Name = name });

    private static string ExtractPlainText(string html)
    {
        var fragment = Parser.ParseFragment(html, null!);
        var text = string.Concat(fragment.Select(node => node.TextContent));
        return WhitespaceRegex().Replace(text, " ").Trim();
    }

    private static string Preview(string plainText) =>
        plainText.Length <= 240 ? plainText : plainText[..240];

    private static string DeriveTitle(string plainText, int index)
    {
        var firstLine = plainText.Split('\n')
            .Select(line => line.Trim())
            .FirstOrDefault(line => line.Length > 0);

        if (string.IsNullOrEmpty(firstLine))
        {
            return $"Legacy template {index + 1}";
        }

        return firstLine.Length <= 60 ? firstLine : firstLine[..60] + "…";
    }

    private enum LegacyContentType
    {
        Html = 1,
        Rtf = 2,
        Text = 3,
        File = 4,
    }

    private sealed class LegacyClipboardItem
    {
        public LegacyTemplateItem? ClipboardItem { get; set; }

        // Newtonsoft wrote lowercase property names; case-insensitive matching maps them.
        public int Index { get; set; }
    }

    private sealed class LegacyTemplateItem
    {
        public string? Body { get; set; }

        public LegacyContentType Type { get; set; }

        public string? Data { get; set; }
    }
}

/// <summary>Thrown when the selected file is not a parseable legacy ClipboardItems.json.</summary>
public sealed class LegacyMigrationException : Exception
{
    public LegacyMigrationException(string message)
        : base(message)
    {
    }

    public LegacyMigrationException(string message, Exception inner)
        : base(message, inner)
    {
    }
}
