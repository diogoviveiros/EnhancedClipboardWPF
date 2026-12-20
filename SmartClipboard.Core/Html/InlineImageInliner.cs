using System.Text.RegularExpressions;
using AngleSharp;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;

namespace SmartClipboard.Core.Html;

/// <summary>Outcome of an <see cref="InlineImageInliner"/> pass.</summary>
/// <param name="Html">HTML with resolvable local images replaced by base64 data URIs.</param>
/// <param name="InlinedCount">Images successfully embedded as <c>data:</c> URIs.</param>
/// <param name="MissingCount">Local paths that could not be read; their <c>src</c> is left untouched.</param>
public sealed record InlineImageResult(string Html, int InlinedCount, int MissingCount);

/// <summary>
/// Converts accessible local <c>&lt;img src&gt;</c> paths (<c>C:\...</c>,
/// <c>file:///...</c>) into self-contained base64 <c>data:</c> URIs so copied
/// Outlook/Word signatures never rot when the original file moves (ADR-0003).
/// Remote (<c>https:</c>) and already-inlined (<c>data:</c>) sources are left
/// alone, and unreadable local paths fall back gracefully with a warning count
/// instead of throwing.
/// </summary>
public sealed partial class InlineImageInliner
{
    private static readonly IHtmlParser Parser = new HtmlParser();

    private static readonly Dictionary<string, string> MimeByExtension = new(StringComparer.OrdinalIgnoreCase)
    {
        [".png"] = "image/png",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".gif"] = "image/gif",
        [".webp"] = "image/webp",
    };

    // Windows drive paths (C:\..., C:/...) and UNC shares (\\server\share).
    [GeneratedRegex(@"^([A-Za-z]:[\\/]|\\\\)")]
    private static partial Regex WindowsPathRegex();

    public InlineImageResult Inline(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return new InlineImageResult(html ?? string.Empty, 0, 0);
        }

        var fragment = Parser.ParseFragment(html, null!);
        var inlined = 0;
        var missing = 0;

        foreach (var img in fragment.QuerySelectorAll("img[src]"))
        {
            var src = img.GetAttribute("src");
            if (string.IsNullOrWhiteSpace(src) || !TryResolveLocalPath(src, out var path))
            {
                continue; // remote, data:, or non-local source: leave untouched
            }

            if (MimeByExtension.TryGetValue(Path.GetExtension(path), out var mime) && File.Exists(path))
            {
                try
                {
                    var base64 = Convert.ToBase64String(File.ReadAllBytes(path));
                    img.SetAttribute("src", $"data:{mime};base64,{base64}");
                    inlined++;
                    continue;
                }
                catch (IOException)
                {
                    // Unreadable (locked/access denied): treated as missing below.
                }
                catch (UnauthorizedAccessException)
                {
                }
            }

            missing++; // broken local path: keep original src and report the count
        }

        var result = new System.Text.StringBuilder();
        foreach (var node in fragment)
        {
            result.Append(node.ToHtml());
        }

        return new InlineImageResult(result.ToString(), inlined, missing);
    }

    private static bool TryResolveLocalPath(string src, out string path)
    {
        path = string.Empty;
        if (Uri.TryCreate(src, UriKind.Absolute, out var uri) && uri.IsFile)
        {
            path = uri.LocalPath;
            return true;
        }

        if (WindowsPathRegex().IsMatch(src) || Path.IsPathRooted(src))
        {
            path = src;
            return true;
        }

        return false;
    }
}
