using Ganss.Xss;

namespace SmartClipboard.Core.Html;

/// <summary>
/// Strips executable and injection vectors (<c>script</c>, <c>iframe</c>,
/// <c>object</c>, <c>embed</c>, inline <c>on*</c> handlers, <c>javascript:</c>
/// URLs) from HTML while preserving rich Outlook/Teams/Word formatting:
/// tables, lists, inline CSS styles, https/mailto links, and
/// <c>data:image/*</c> inline images. Editor chip attributes
/// (<c>data-sc-var</c>, <c>data-sc-macro</c>, …) survive via data-attribute
/// passthrough so Edit HTML Source round-trips never destroy Variable Chips.
/// </summary>
public sealed class HtmlSanitizationService
{
    private readonly HtmlSanitizer _sanitizer = CreateSanitizer();

    /// <summary>Sanitizes an HTML fragment, removing active content vectors.</summary>
    public string Sanitize(string? html) =>
        string.IsNullOrEmpty(html) ? string.Empty : _sanitizer.Sanitize(html);

    private static HtmlSanitizer CreateSanitizer()
    {
        var sanitizer = new HtmlSanitizer
        {
            // data-sc-var / data-sc-macro / data-sc-* chip metadata must survive.
            AllowDataAttributes = true,
        };

        // Hyperlink and image attributes used by the rich editor output. The
        // class attribute carries the chip styling hooks (sc-chip …).
        sanitizer.AllowedAttributes.Add("target");
        sanitizer.AllowedAttributes.Add("rel");
        sanitizer.AllowedAttributes.Add("alt");
        sanitizer.AllowedAttributes.Add("width");
        sanitizer.AllowedAttributes.Add("height");
        sanitizer.AllowedAttributes.Add("class");

        // HtmlSanitizer 9.x defaults to http/https only. mailto links and
        // base64 inline images (data:) are part of the editor's output.
        sanitizer.AllowedSchemes.Add("mailto");
        sanitizer.AllowedSchemes.Add("data");

        // data: is allowed for images only — data:text/html or data:script
        // payloads stay blocked even though the scheme itself is listed.
        sanitizer.FilterUrl += (_, args) =>
        {
            if (args.OriginalUrl.StartsWith("data:", StringComparison.OrdinalIgnoreCase)
                && !args.OriginalUrl.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase))
            {
                args.SanitizedUrl = null;
            }
        };

        return sanitizer;
    }
}
