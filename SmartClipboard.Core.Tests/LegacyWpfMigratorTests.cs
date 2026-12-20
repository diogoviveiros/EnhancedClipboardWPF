using SmartClipboard.Core.Migration;
using SmartClipboard.Core.Templates;

namespace SmartClipboard.Core.Tests;

public class LegacyWpfMigratorTests : TempDirectoryTestBase
{
    private readonly LegacyWpfMigrator _migrator = new();

    private static string LegacyJson(params string[] items) =>
        "[" + string.Join(",", items.Select((item, i) =>
            $$"""{"clipboardItem":{{item}},"index":{{i}}}""")) + "]";

    private static string Item(string body, int type) =>
        $$"""{"body":{{System.Text.Json.JsonSerializer.Serialize(body)}},"type":{{type}},"data":""}""";

    [Fact]
    public void EmptyFileImportsNothingWithoutThrowing()
    {
        // The legacy repo shipped a zero-byte ClipboardItems.json.
        var (templates, report) = _migrator.MigrateJson("");
        Assert.Empty(templates);
        Assert.Equal(0, report.Imported);

        (templates, report) = _migrator.MigrateJson("   ");
        Assert.Empty(templates);

        (templates, report) = _migrator.MigrateJson("null");
        Assert.Empty(templates);
    }

    [Fact]
    public void MalformedJsonReportsClearError()
    {
        Assert.Throws<LegacyMigrationException>(() => _migrator.MigrateJson("{ not json"));
    }

    [Fact]
    public void CfHtmlFramingIsStrippedAndScriptRemoved()
    {
        var body =
            "Version:0.9\r\nStartHTML:00000091\r\nEndHTML:00000200\r\nStartFragment:00000123\r\nEndFragment:00000164\r\n" +
            "<html>\r\n<body>\r\n<!--StartFragment-->" +
            "<p>Hello world</p><script>alert(1)</script>" +
            "<!--EndFragment-->\r\n</body>\r\n</html>";

        var (templates, report) = _migrator.MigrateJson(LegacyJson(Item(body, 1)));

        Assert.Equal(1, report.Imported);
        var template = Assert.Single(templates);
        Assert.Equal(PasteMode.RichTextHtml, template.PasteMode);
        Assert.Contains("<p>Hello world</p>", template.HtmlBody);
        Assert.DoesNotContain("StartFragment", template.HtmlBody);
        Assert.DoesNotContain("Version:0.9", template.HtmlBody);
        Assert.DoesNotContain("<script", template.HtmlBody);
        Assert.Equal("Hello world", template.PlainTextBody);
    }

    [Fact]
    public void LegacyMarkersBecomeVariableTokens()
    {
        // Spec scenario: escaped [--&gt;SR Number&lt;--] and raw [-->Customer Name<--].
        var body =
            "<p>Case for [--&gt;SR Number&lt;--] opened by [-->Customer Name<--] today.</p>";

        var (templates, report) = _migrator.MigrateJson(LegacyJson(Item(body, 1)));

        var template = Assert.Single(templates);
        Assert.Contains("{{$SR Number}}", template.HtmlBody);
        Assert.Contains("{{$Customer Name}}", template.HtmlBody);
        Assert.DoesNotContain("[--&gt;", template.HtmlBody);
        Assert.DoesNotContain("[-->", template.HtmlBody);
        Assert.Equal(
            new[] { "SR Number", "Customer Name" },
            template.Variables.Select(v => v.Name).ToArray());
    }

    [Fact]
    public void PlainTextItemWithMarkersImportsAsPlainText()
    {
        var (templates, _) = _migrator.MigrateJson(LegacyJson(Item("Hi [-->Name<--], welcome!", 3)));

        var template = Assert.Single(templates);
        Assert.Equal(PasteMode.PlainTextCode, template.PasteMode);
        Assert.Equal("Hi {{$Name}}, welcome!", template.PlainTextBody);
        Assert.Equal("", template.HtmlBody);
        Assert.Single(template.Variables);
        Assert.Equal("Name", template.Variables[0].Name);
    }

    [Fact]
    public void MislabeledRtfWithoutHeaderImportsAsPlainText()
    {
        // Legacy bug: plain text saved with ContentType.RTF = 2 and no RTF header.
        var (templates, report) = _migrator.MigrateJson(LegacyJson(Item("Just plain text, no RTF here.", 2)));

        var template = Assert.Single(templates);
        Assert.Equal(PasteMode.PlainTextCode, template.PasteMode);
        Assert.Equal("Just plain text, no RTF here.", template.PlainTextBody);
        Assert.Contains(report.Warnings, w => w.Contains("mislabeled", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void GenuineRtfIsKeptLosslesslyAsPlainText()
    {
        var (templates, report) = _migrator.MigrateJson(LegacyJson(Item(@"{\rtf1\ansi Hello}", 2)));

        var template = Assert.Single(templates);
        Assert.Equal(PasteMode.PlainTextCode, template.PasteMode);
        Assert.Equal(@"{\rtf1\ansi Hello}", template.PlainTextBody);
        Assert.Contains(report.Warnings, w => w.Contains("RTF", StringComparison.Ordinal));
    }

    [Fact]
    public void LocalImagePathsBecomeBase64DataUris()
    {
        var imagePath = TempFilePath("signature.png");
        File.WriteAllBytes(imagePath, [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
        var expected = Convert.ToBase64String([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);

        var body = $"""<p><img src="file://{imagePath}"></p>""";
        var (templates, report) = _migrator.MigrateJson(LegacyJson(Item(body, 1)));

        var template = Assert.Single(templates);
        Assert.Contains($"data:image/png;base64,{expected}", template.HtmlBody);
        Assert.Equal(1, report.InlinedImages);
        Assert.Equal(0, report.MissingImages);
    }

    [Fact]
    public void MissingLocalImageIsCountedAndImportContinues()
    {
        var body = """<p><img src="C:\Users\nobody\sig.png"></p>""";
        var (templates, report) = _migrator.MigrateJson(LegacyJson(Item(body, 1)));

        Assert.Single(templates);
        Assert.Equal(0, report.InlinedImages);
        Assert.Equal(1, report.MissingImages);
        Assert.NotEmpty(report.Warnings);
    }

    [Fact]
    public void FileEntriesAndMalformedItemsAreSkipped()
    {
        var json = LegacyJson(
            Item(@"C:\dropped\report.pdf", 4),
            Item("valid text", 3),
            """{"body":null,"type":3,"data":""}""",
            "null");

        var (templates, report) = _migrator.MigrateJson(json);

        Assert.Equal(1, report.Imported);
        Assert.Equal(3, report.Skipped); // File entry + null body + null item
        Assert.Equal("valid text", Assert.Single(templates).PlainTextBody);
    }

    [Fact]
    public void MixedPayloadImportsAndReportsCounts()
    {
        var json = LegacyJson(
            Item("<p><b>HTML</b> item</p>", 1),
            Item("plain item", 3),
            Item(@"C:\files\x.zip", 4),
            Item(@"{\rtf1\ansi rtf item}", 2));

        var (templates, report) = _migrator.MigrateJson(json);

        Assert.Equal(3, report.Imported);
        Assert.Equal(1, report.Skipped);
        Assert.Equal(3, templates.Count);
        Assert.Equal(new[] { 0, 1, 2 }, templates.Select(t => t.SortOrder).ToArray());
        Assert.Equal("HTML item", templates[0].PlainTextPreview);
        Assert.Equal("plain item", templates[0 + 1].Title);
    }

    [Fact]
    public void TitleFallsBackToLegacyTemplateIndexName()
    {
        var (templates, _) = _migrator.MigrateJson(LegacyJson(Item("<p>   </p>", 1)));

        var template = Assert.Single(templates);
        Assert.Equal("Legacy template 1", template.Title);
    }
}
