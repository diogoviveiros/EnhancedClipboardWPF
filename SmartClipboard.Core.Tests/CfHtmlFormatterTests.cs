using System.Text;
using SmartClipboard.Core.Html;

namespace SmartClipboard.Core.Tests;

public class CfHtmlFormatterTests
{
    [Fact]
    public void WrapFragment_ProducesVersion09HeaderWithZeroPaddedOffsets()
    {
        var wrapped = CfHtmlFormatter.WrapFragment("<p>hi</p>");
        var lines = wrapped.Split("\r\n");

        Assert.StartsWith("Version:0.9", lines[0]);
        Assert.Matches(@"^StartHTML:\d{8}$", lines[1]);
        Assert.Matches(@"^EndHTML:\d{8}$", lines[2]);
        Assert.Matches(@"^StartFragment:\d{8}$", lines[3]);
        Assert.Matches(@"^EndFragment:\d{8}$", lines[4]);
    }

    [Fact]
    public void WrapFragment_AsciiOffsetsMatchByteLengths()
    {
        const string fragment = "<p>hi</p>";
        var wrapped = CfHtmlFormatter.WrapFragment(fragment);
        var bytes = Encoding.UTF8.GetBytes(wrapped);

        Assert.Equal(0, ParseOffset(wrapped, "StartHTML"));
        Assert.Equal(bytes.Length, ParseOffset(wrapped, "EndHTML"));

        var start = ParseOffset(wrapped, "StartFragment");
        var end = ParseOffset(wrapped, "EndFragment");
        Assert.Equal(Encoding.UTF8.GetByteCount(fragment), end - start);
        Assert.Equal(fragment, Encoding.UTF8.GetString(bytes, start, end - start));
    }

    [Fact]
    public void WrapFragment_OffsetsAreUtf8ByteAccurateForEmoji()
    {
        const string fragment = "<p>héllo 🎉 café ☕</p>";
        var wrapped = CfHtmlFormatter.WrapFragment(fragment);
        var bytes = Encoding.UTF8.GetBytes(wrapped);

        var start = ParseOffset(wrapped, "StartFragment");
        var end = ParseOffset(wrapped, "EndFragment");

        // Offsets index bytes, so decoding the range must reproduce the fragment exactly.
        Assert.Equal(fragment, Encoding.UTF8.GetString(bytes, start, end - start));
        Assert.Equal(bytes.Length, ParseOffset(wrapped, "EndHTML"));
    }

    [Theory]
    [InlineData("<p>plain ascii</p>")]
    [InlineData("<p>héllo 🎉 ünïcödé ☕</p>")]
    [InlineData("<div><span style=\"color:red\">Outlook</span> <img src=\"data:image/png;base64,AAA=\" alt=\"sig\"></div>")]
    [InlineData("just plain text, no tags at all")]
    [InlineData("")]
    public void RoundTrip_ExtractReturnsOriginalFragment(string fragment) =>
        Assert.Equal(fragment, CfHtmlFormatter.ExtractFragment(CfHtmlFormatter.WrapFragment(fragment)));

    [Fact]
    public void ExtractFragment_HandlesRealisticOutlookCfHtml()
    {
        var outlook = CfHtmlFormatter.WrapFragment(
            "<p class=MsoNormal>Hi <b>there</b> <span>café ☕</span></p>")
            .Replace("<html><body>", "<html xmlns:v=\"urn:schemas-microsoft-com:vml\"><body lang=EN-US>");

        var fragment = CfHtmlFormatter.ExtractFragment(outlook);

        Assert.Equal("<p class=MsoNormal>Hi <b>there</b> <span>café ☕</span></p>", fragment);
    }

    [Fact]
    public void ExtractFragment_FallsBackToBodyWhenNoMarkers()
    {
        const string html = "<html><head><title>t</title></head><body><p>content</p></body></html>";
        Assert.Equal("<p>content</p>", CfHtmlFormatter.ExtractFragment(html));
    }

    [Theory]
    [InlineData("plain text stays intact")]
    [InlineData("multi-byte ✓ émojis 🎉 survive")]
    public void ExtractFragment_PassesThroughPlainTextWithoutThrowing(string plain) =>
        Assert.Equal(plain, CfHtmlFormatter.ExtractFragment(plain));

    [Fact]
    public void ExtractFragment_NullAndEmptyAreSafe()
    {
        Assert.Equal(string.Empty, CfHtmlFormatter.ExtractFragment(null));
        Assert.Equal(string.Empty, CfHtmlFormatter.ExtractFragment(string.Empty));
    }

    [Fact]
    public void WrapFragment_IsIdempotentForAlreadyWrappedInput()
    {
        var once = CfHtmlFormatter.WrapFragment("<p>hi</p>");
        var twice = CfHtmlFormatter.WrapFragment(once);

        Assert.Equal(once, twice);
    }

    [Fact]
    public void WrapFragment_NullBecomesEmptyDocumentWithoutThrowing()
    {
        var wrapped = CfHtmlFormatter.WrapFragment(null);
        Assert.StartsWith("Version:0.9", wrapped);
        Assert.Equal(string.Empty, CfHtmlFormatter.ExtractFragment(wrapped));
    }

    private static int ParseOffset(string cfHtml, string key)
    {
        var line = cfHtml.Split("\r\n").Single(l => l.StartsWith(key + ":", StringComparison.Ordinal));
        return int.Parse(line[(key.Length + 1)..]);
    }
}
