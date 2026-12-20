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
    public void StripsSvgDataUriImages()
    {
        // data:image/svg+xml can carry embedded <script>, so it is excluded
        // from the raster-only data: allow-list (ADR-0003 / design decision 2).
        var svg = Convert.ToBase64String(
            System.Text.Encoding.UTF8.GetBytes("<svg xmlns=\"http://www.w3.org/2000/svg\"><script>alert(1)</script></svg>"));
        var result = _service.Sanitize($"<img src=\"data:image/svg+xml;base64,{svg}\" alt=\"evil\">");
        Assert.DoesNotContain("data:image/svg+xml", result);
        Assert.DoesNotContain("alert(1)", result);
    }

    [Theory]
    [InlineData("png")]
    [InlineData("jpeg")]
    [InlineData("gif")]
    [InlineData("webp")]
    public void PreservesRasterBase64DataImages(string mime)
    {
        var result = _service.Sanitize($"<img src=\"data:image/{mime};base64,iVBORw0KGgo=\" alt=\"logo\">");
        Assert.Contains($"data:image/{mime};base64,iVBORw0KGgo=", result);
    }

    [Fact]
    public void StripsCombinedXssPayloadVector()
    {
        // The exact spec scenario: script tag, inline handler, and javascript: link together.
        var result = _service.Sanitize(
            "<div><script>alert(1)</script>" +
            "<img src=\"x\" onerror=\"steal()\">" +
            "<a href=\"javascript:void(0)\">click</a></div>");
        Assert.DoesNotContain("<script", result);
        Assert.DoesNotContain("onerror", result);
        Assert.DoesNotContain("javascript:", result);
        Assert.Contains("click</a>", result);
    }

    [Fact]
    public void PreservesComplexOutlookSignatureFixture()
    {
        var source = """
            <html xmlns:o="urn:schemas-microsoft-com:office:office" xmlns:v="urn:schemas-microsoft-com:vml">
            <head><style>v\\:* {behavior:url(#default#VML);}</style></head>
            <body>
              <div class="Signature">
                <p class="MsoNormal" style="margin:0in">
                  <span style="font-family:'Calibri',sans-serif;font-size:11pt;color:#1f4e79">
                    <b>Jane Doe</b> — <i>Support Lead</i>
                  </span>
                </p>
                <ol start="1"><li style="mso-margin-top-alt:auto">First step</li><li>Second step</li></ol>
                <table border="0" cellpadding="4" style="border-collapse:collapse;width:480px">
                  <tbody>
                    <tr><td style="padding:6px;border:1px solid #cccccc">
                      <img src="data:image/png;base64,iVBORw0KGgoAAAANSUhEUg==" width="120" height="40" alt="Contoso logo">
                    </td>
                    <td>
                      <a href="https://contoso.com/support" target="_blank">Support portal</a><br>
                      <a href="mailto:support@contoso.com">support@contoso.com</a>
                    </td></tr>
                  </tbody>
                </table>
                <p style="text-align:center"><u>www.contoso.com</u></p>
              </div>
            </body></html>
            """;
        var result = _service.Sanitize(source);

        Assert.Contains("<b>Jane Doe</b>", result);
        Assert.Contains("<i>Support Lead</i>", result);
        Assert.Contains("<u>www.contoso.com</u>", result);
        Assert.Contains("<ol", result);
        Assert.Contains("First step</li>", result);
        Assert.Contains("<table", result);
        Assert.Contains("<td", result);
        Assert.Contains("font-family:", result);
        Assert.Contains("https://contoso.com/support", result);
        Assert.Contains("mailto:support@contoso.com", result);
        Assert.Contains("data:image/png;base64,iVBORw0KGgoAAAANSUhEUg==", result);
        Assert.DoesNotContain("<script", result);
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
