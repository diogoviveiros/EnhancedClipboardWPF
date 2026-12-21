using SmartClipboard.Core.Html;
using SmartClipboard.Core.Templates;

namespace SmartClipboard.Core.Tests;

public class CaptureClassificationServiceTests
{
    private readonly CaptureClassificationService _service = new();

    [Fact]
    public void HtmlOnlyPayload_ClassifiesAsRichHtmlAndDerivesTitle()
    {
        var result = _service.Classify("<p>Hello <b>World</b> from Outlook</p>", null);

        Assert.Equal(PasteMode.RichTextHtml, result.Mode);
        Assert.Equal("Hello World from Outlook", result.Title);
        Assert.Equal("Hello World from Outlook", result.PlainText);
        Assert.Contains("<b>World</b>", result.Html);
    }

    [Fact]
    public void PlainTextOnlyPayload_ClassifiesAsPlainTextCode()
    {
        var result = _service.Classify(null, "git commit -m 'fix'");

        Assert.Equal(PasteMode.PlainTextCode, result.Mode);
        Assert.Equal("git commit -m 'fix'", result.Title);
        Assert.Equal(string.Empty, result.Html);
    }

    [Fact]
    public void BothFlavorsPresent_RichHtmlWinsAndProvidedTextIsKept()
    {
        var result = _service.Classify("<p>rich</p>", "plain flavor");

        Assert.Equal(PasteMode.RichTextHtml, result.Mode);
        Assert.Equal("plain flavor", result.PlainText);
    }

    [Fact]
    public void EmptyPayloads_FallBackToPlainTextWithEmptyTitle()
    {
        var result = _service.Classify("   ", null);

        Assert.Equal(PasteMode.PlainTextCode, result.Mode);
        Assert.Equal(string.Empty, result.Title);
    }

    [Fact]
    public void GenerateTitle_SkipsWhitespaceOnlyLeadingLines()
    {
        var title = CaptureClassificationService.GenerateTitle("\n   \n\t\nReal first line\nsecond line");
        Assert.Equal("Real first line", title);
    }

    [Fact]
    public void GenerateTitle_TruncatesLongFirstLineAtWordBoundary()
    {
        const string line = "The quick brown fox jumps over the lazy dog while nobody watches";
        var title = CaptureClassificationService.GenerateTitle(line);

        Assert.True(title.Length <= CaptureClassificationService.MaxTitleLength + 1);
        Assert.EndsWith("…", title);
        Assert.StartsWith("The quick brown fox jumps over the", title);
        Assert.DoesNotContain("lazy dog", title); // cut before the 40-char mark at a space
    }

    [Fact]
    public void GenerateTitle_HardCutsSingleLongToken()
    {
        var title = CaptureClassificationService.GenerateTitle(new string('x', 100));

        Assert.Equal(new string('x', 40) + "…", title);
    }

    [Fact]
    public void GenerateTitle_CollapsesInlineWhitespaceRuns()
    {
        Assert.Equal("spaced out line", CaptureClassificationService.GenerateTitle("  spaced    out\tline  "));
    }

    [Fact]
    public void GenerateTitle_UsesFirstLineOfMultilineText() =>
        Assert.Equal("first", CaptureClassificationService.GenerateTitle("first\nsecond\nthird"));

    [Fact]
    public void GenerateTitle_EmptyOrWhitespaceReturnsEmpty()
    {
        Assert.Equal(string.Empty, CaptureClassificationService.GenerateTitle(null));
        Assert.Equal(string.Empty, CaptureClassificationService.GenerateTitle("  \n\t \n"));
    }

    [Fact]
    public void HtmlToPlainText_ConvertsBlockBoundariesToNewlinesAndDecodesEntities() =>
        Assert.Equal(
            "one\ntwo\nthree & more",
            CaptureClassificationService.HtmlToPlainText("<p>one</p><p>two</p><div>three &amp; more</div>"));

    [Fact]
    public void Classify_MultilineHtml_UsesFirstParagraphAsTitle()
    {
        var result = _service.Classify("<h2>Weekly status</h2><p>details follow</p>", null);

        Assert.Equal("Weekly status", result.Title);
        Assert.Equal("Weekly status\ndetails follow", result.PlainText);
    }
}
