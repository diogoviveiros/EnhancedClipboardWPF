using SmartClipboard.Core.Html;

namespace SmartClipboard.Core.Tests;

public class HtmlSanitizationServiceTests
{
    private readonly HtmlSanitizationService _service = new();

    [Fact]
    public void StripsScriptTags()
    {
        var result = _service.Sanitize("<p>hi</p><script>alert(1)</script>");
        Assert.DoesNotContain("<script", result);
        Assert.DoesNotContain("alert(1)", result);
        Assert.Contains("<p>hi</p>", result);
    }

    [Fact]
    public void StripsInlineEventHandlers()
    {
        var result = _service.Sanitize("<img src=\"x\" onerror=\"steal()\">");
        Assert.DoesNotContain("onerror", result);
    }

    [Fact]
    public void StripsJavaScriptUrls()
    {
        var result = _service.Sanitize("<a href=\"javascript:void(0)\">click</a>");
        Assert.DoesNotContain("javascript:", result);
        Assert.Contains("click</a>", result);
    }

    [Fact]
    public void StripsFramesAndObjects()
    {
        var result = _service.Sanitize(
            "<iframe src=\"https://evil.test\"></iframe><object data=\"x\"></object><embed src=\"y\">");
        Assert.DoesNotContain("<iframe", result);
        Assert.DoesNotContain("<object", result);
        Assert.DoesNotContain("<embed", result);
    }

    [Fact]
    public void PreservesOutlookStyleFormatting()
    {
        var source =
            "<p><span style=\"color:#0078d4;font-weight:bold\">styled</span></p>" +
            "<ol><li>step</li></ol>" +
            "<a href=\"https://contoso.com\">link</a>" +
            "<a href=\"mailto:a@b.com\">mail</a>" +
            "<table><tbody><tr><td>cell</td></tr></tbody></table>" +
            "<img src=\"data:image/png;base64,iVBORw0KGgo=\" alt=\"logo\">";
        var result = _service.Sanitize(source);
        // Inline styles survive; the CSS factory normalizes #0078d4 to rgba(...).
        Assert.Contains("<span style=\"color:", result);
        Assert.Contains("styled</span>", result);
        Assert.Contains("<ol><li>step</li></ol>", result);
        Assert.Contains("https://contoso.com", result);
        Assert.Contains("mailto:a@b.com", result);
        Assert.Contains("<table>", result);
        Assert.Contains("data:image/png;base64,iVBORw0KGgo=", result);
    }

    [Fact]
    public void StripsNonImageDataUrls()
    {
        // data: is allowed for images only (base64 of "<script>alert(1)</script>").
        var result = _service.Sanitize(
            "<a href=\"data:text/html;base64,PHNjcmlwdD5hbGVydCgxKTwvc2NyaXB0Pg==\">x</a>");
        Assert.DoesNotContain("data:text/html", result);
    }

    [Fact]
    public void PreservesEditorChipDataAttributes()
    {
        var source =
            "<span data-sc-var=\"Timezone\" data-sc-type=\"dropdown\" " +
            "data-sc-choices=\"EST|CST|PST\" data-sc-default=\"EST\" " +
            "data-sc-required=\"true\">{{$Timezone}}</span>" +
            "<span data-sc-macro=\"date\">{{@date}}</span>";
        var result = _service.Sanitize(source);
        Assert.Contains("data-sc-var=\"Timezone\"", result);
        Assert.Contains("data-sc-type=\"dropdown\"", result);
        Assert.Contains("data-sc-choices=\"EST|CST|PST\"", result);
        Assert.Contains("data-sc-macro=\"date\"", result);

        var chip = _service.Sanitize("<span class=\"sc-chip sc-chip-variable\">{{$Name}}</span>");
        Assert.Contains("class=\"sc-chip sc-chip-variable\"", chip);
    }

    [Fact]
    public void EmptyInputReturnsEmpty()
    {
        Assert.Equal(string.Empty, _service.Sanitize(null));
        Assert.Equal(string.Empty, _service.Sanitize(string.Empty));
    }
}
