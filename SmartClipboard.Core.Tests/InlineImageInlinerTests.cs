using SmartClipboard.Core.Html;

namespace SmartClipboard.Core.Tests;

public class InlineImageInlinerTests : TempDirectoryTestBase
{
    private readonly InlineImageInliner _inliner = new();

    // Smallest valid 1x1 PNG and a JPEG SOI/EOI marker pair; content only
    // needs to be opaque bytes because the inliner embeds files verbatim.
    private static readonly byte[] PngBytes =
    [
        0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D,
        0x49, 0x48, 0x44, 0x52, 0x00, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x01,
    ];

    private static readonly byte[] JpegBytes = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46, 0xFF, 0xD9];

    private string WriteImage(string name, byte[] bytes)
    {
        var path = TempFilePath(name);
        File.WriteAllBytes(path, bytes);
        return path;
    }

    [Fact]
    public void InlinesPngViaFileUri()
    {
        var path = WriteImage("logo.png", PngBytes);
        var result = _inliner.Inline($"<p><img src=\"file://{path}\" alt=\"logo\"></p>");

        Assert.Equal(1, result.InlinedCount);
        Assert.Equal(0, result.MissingCount);
        Assert.Contains("data:image/png;base64," + Convert.ToBase64String(PngBytes), result.Html);
        Assert.DoesNotContain("file://", result.Html);
    }

    [Fact]
    public void InlinesJpegViaPlainPath()
    {
        var path = WriteImage("photo.jpeg", JpegBytes);
        var result = _inliner.Inline($"<img src=\"{path}\">");

        Assert.Equal(1, result.InlinedCount);
        Assert.Contains("data:image/jpeg;base64," + Convert.ToBase64String(JpegBytes), result.Html);
    }

    [Fact]
    public void MissingFileFallsBackGracefully()
    {
        var missing = TempFilePath("gone.png");
        var result = _inliner.Inline($"<p>hi <img src=\"file://{missing}\"></p>");

        Assert.Equal(0, result.InlinedCount);
        Assert.Equal(1, result.MissingCount);
        Assert.Contains("hi", result.Html);
        Assert.Contains(missing, result.Html); // original src preserved
    }

    [Fact]
    public void InaccessibleWindowsPathCountsAsMissing()
    {
        // A legacy C:\ path can never resolve on this test host; it must be
        // reported as missing without throwing.
        var result = _inliner.Inline("<img src=\"C:\\Users\\digoo\\Pictures\\sig.png\">");
        Assert.Equal(0, result.InlinedCount);
        Assert.Equal(1, result.MissingCount);
    }

    [Fact]
    public void RemoteAndAlreadyInlinedSourcesAreUntouched()
    {
        var source =
            "<img src=\"https://contoso.com/logo.png\">" +
            "<img src=\"data:image/png;base64,iVBORw0KGgo=\">" +
            "<img src=\"cid:inline1@outlook.com\">";
        var result = _inliner.Inline(source);

        Assert.Equal(0, result.InlinedCount);
        Assert.Equal(0, result.MissingCount);
        Assert.Contains("https://contoso.com/logo.png", result.Html);
        Assert.Contains("data:image/png;base64,iVBORw0KGgo=", result.Html);
    }

    [Fact]
    public void MixedSourcesInlineSomeAndCountMissing()
    {
        var path = WriteImage("ok.gif", PngBytes);
        var result = _inliner.Inline(
            $"<div><img src=\"{path}\"><img src=\"C:\\nope\\missing.png\"></div>");

        Assert.Equal(1, result.InlinedCount);
        Assert.Equal(1, result.MissingCount);
    }

    [Fact]
    public void EmptyOrNullInputIsSafe()
    {
        Assert.Equal(string.Empty, _inliner.Inline(null).Html);
        Assert.Equal(0, _inliner.Inline(string.Empty).InlinedCount);
    }
}
