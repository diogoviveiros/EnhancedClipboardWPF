using SmartClipboard.Core.Html;
using SmartClipboard.Core.Packs;
using SmartClipboard.Core.Storage;
using SmartClipboard.Core.Templates;

namespace SmartClipboard.Core.Tests;

public class TemplatePackServiceTests : TempDirectoryTestBase
{
    private readonly HtmlSanitizationService _sanitizer = new();

    private (TemplatePackService Service, SqliteTemplateRepository Repository) CreatePair(string name = "store.db")
    {
        var repository = new SqliteTemplateRepository(TempFilePath(name));
        return (new TemplatePackService(repository, _sanitizer), repository);
    }

    private static TemplateRecord Sample(string title, string[] tags, string html = "<p>hello</p>") => new()
    {
        Title = title,
        Tags = new(tags),
        HtmlBody = html,
        PlainTextBody = "hello",
        PlainTextPreview = "hello",
        Variables = { new VariableDefinition { Name = "Name", DefaultValue = "there" } },
    };

    [Fact]
    public async Task ExportImportRoundTripsAllTemplates()
    {
        var (service, repository) = CreatePair();
        await repository.InitializeAsync();
        await repository.UpsertAsync(Sample("Support reply", new[] { "support" }));
        await repository.UpsertAsync(Sample("Code snippet", new[] { "dev" }, "<pre>var x = 1;</pre>"));

        var packPath = TempFilePath("team" + TemplatePackService.FileExtension);
        await service.ExportAsync(packPath, TemplatePackFilter.All);

        var json = await File.ReadAllTextAsync(packPath);
        Assert.Contains("\"schemaVersion\": 1", json);

        // Import into a second, empty store.
        var (otherService, otherRepository) = CreatePair("other.db");
        await otherRepository.InitializeAsync();
        var result = await otherService.ImportAsync(otherService.Load(packPath));

        Assert.Equal(2, result.Imported);
        Assert.Equal(0, result.Skipped);
        var titles = (await otherRepository.GetSummariesAsync()).Select(s => s.Title).OrderBy(t => t).ToArray();
        Assert.Equal(new[] { "Code snippet", "Support reply" }, titles);

        var full = await otherRepository.GetByIdAsync(
            (await otherRepository.GetSummariesAsync()).First(s => s.Title == "Support reply").Id);
        Assert.Equal("<p>hello</p>", full!.HtmlBody);
        Assert.Single(full.Variables);
        Assert.Equal("Name", full.Variables[0].Name);
    }

    [Fact]
    public async Task ExportByTagIncludesOnlyMatchingTemplates()
    {
        var (service, repository) = CreatePair();
        await repository.InitializeAsync();
        await repository.UpsertAsync(Sample("Support A", new[] { "Support" }));
        await repository.UpsertAsync(Sample("Support B", new[] { "support", "email" }));
        await repository.UpsertAsync(Sample("Unrelated", new[] { "personal" }));

        var pack = await service.BuildPackAsync(new TemplatePackFilter(TemplatePackFilterMode.Tags)
        {
            Tags = new[] { "Support" },
        });

        Assert.Equal(2, pack.Templates.Count);
        Assert.All(pack.Templates, t => Assert.Contains("support", t.Tags, StringComparer.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task ExportBySelectedIdsIncludesOnlySelection()
    {
        var (service, repository) = CreatePair();
        await repository.InitializeAsync();
        var a = Sample("A", Array.Empty<string>());
        var b = Sample("B", Array.Empty<string>());
        await repository.UpsertManyAsync(new[] { a, b });

        var pack = await service.BuildPackAsync(new TemplatePackFilter(TemplatePackFilterMode.SelectedIds)
        {
            Ids = new[] { b.Id },
        });

        Assert.Single(pack.Templates);
        Assert.Equal("B", pack.Templates[0].Title);
    }

    [Fact]
    public async Task KeepBothLeavesLocalIntactAndSavesCopyUnderFreshId()
    {
        var (service, repository) = CreatePair();
        await repository.InitializeAsync();
        var local = Sample("Shared title", new[] { "support" }, "<p>local version</p>");
        await repository.UpsertAsync(local);

        // Pack carries a template with the same id and title.
        var incoming = new TemplatePack
        {
            Templates = { new TemplateRecord { Id = local.Id, Title = "Shared title", HtmlBody = "<p>remote version</p>" } },
        };

        var result = await service.ImportAsync(incoming, ImportConflictPolicy.KeepBoth);

        Assert.Equal(1, result.Imported);
        var summaries = await repository.GetSummariesAsync();
        Assert.Equal(2, summaries.Count);

        // Original row untouched...
        Assert.Equal("<p>local version</p>", (await repository.GetByIdAsync(local.Id))!.HtmlBody);

        // ...and the copy lives under a new id with a disambiguated title.
        var copy = summaries.Single(s => s.Id != local.Id);
        Assert.Equal("Shared title (Imported)", copy.Title);
    }

    [Fact]
    public async Task SkipDuplicatesSkipsMatchingAndImportsTheRest()
    {
        var (service, repository) = CreatePair();
        await repository.InitializeAsync();
        var local = Sample("Existing", Array.Empty<string>(), "<p>local</p>");
        await repository.UpsertAsync(local);

        var incoming = new TemplatePack
        {
            Templates =
            {
                new TemplateRecord { Id = local.Id, Title = "Existing", HtmlBody = "<p>overwrite attempt</p>" },
                new TemplateRecord { Id = "brand-new-id", Title = "Fresh", HtmlBody = "<p>new</p>" },
            },
        };

        var result = await service.ImportAsync(incoming, ImportConflictPolicy.SkipDuplicates);

        Assert.Equal(1, result.Imported);
        Assert.Equal(1, result.Skipped);
        Assert.Equal("<p>local</p>", (await repository.GetByIdAsync(local.Id))!.HtmlBody);
        Assert.NotNull(await repository.GetByIdAsync("brand-new-id"));
    }

    [Fact]
    public async Task OverwriteMatchingReplacesExistingRow()
    {
        var (service, repository) = CreatePair();
        await repository.InitializeAsync();
        var local = Sample("Existing", Array.Empty<string>(), "<p>old</p>");
        await repository.UpsertAsync(local);

        var incoming = new TemplatePack
        {
            Templates = { new TemplateRecord { Id = local.Id, Title = "Existing", HtmlBody = "<p>new</p>" } },
        };

        var result = await service.ImportAsync(incoming, ImportConflictPolicy.OverwriteMatching);

        Assert.Equal(1, result.Imported);
        Assert.Equal(0, result.Skipped);
        var overwritten = await repository.GetByIdAsync(local.Id);
        Assert.Equal("<p>new</p>", overwritten!.HtmlBody);
        Assert.Single(await repository.GetSummariesAsync());
    }

    [Fact]
    public async Task ImportHonoursPreviewChecklistSelection()
    {
        var (service, repository) = CreatePair();
        await repository.InitializeAsync();

        var incoming = new TemplatePack
        {
            Templates =
            {
                new TemplateRecord { Id = "checked", Title = "Checked", HtmlBody = "<p>a</p>" },
                new TemplateRecord { Id = "unchecked", Title = "Unchecked", HtmlBody = "<p>b</p>" },
            },
        };

        var result = await service.ImportAsync(incoming, ImportConflictPolicy.KeepBoth, new[] { "checked" });

        Assert.Equal(1, result.Imported);
        Assert.NotNull(await repository.GetByIdAsync("checked"));
        Assert.Null(await repository.GetByIdAsync("unchecked"));
    }

    [Fact]
    public async Task ImportSanitizesEveryHtmlBodyBeforePersistence()
    {
        var (service, repository) = CreatePair();
        await repository.InitializeAsync();

        var incoming = new TemplatePack
        {
            Templates =
            {
                new TemplateRecord
                {
                    Id = "dirty",
                    Title = "Dirty",
                    HtmlBody = "<p>hi</p><script>alert(1)</script><img src=\"x\" onerror=\"steal()\">",
                },
            },
        };

        await service.ImportAsync(incoming);

        var stored = await repository.GetByIdAsync("dirty");
        Assert.Contains("<p>hi</p>", stored!.HtmlBody);
        Assert.DoesNotContain("<script", stored.HtmlBody);
        Assert.DoesNotContain("onerror", stored.HtmlBody);
    }

    [Fact]
    public void ParseRejectsMalformedJson()
    {
        var (service, _) = CreatePair();
        var ex = Assert.Throws<TemplatePackException>(() => service.Parse("{ this is not json"));
        Assert.Contains("not a valid template pack", ex.Message);
    }

    [Fact]
    public void ParseRejectsEmptyFile()
    {
        var (service, _) = CreatePair();
        Assert.Throws<TemplatePackException>(() => service.Parse(""));
    }

    [Fact]
    public void ParseRejectsUnsupportedFutureSchemaVersion()
    {
        var (service, _) = CreatePair();
        var ex = Assert.Throws<TemplatePackException>(
            () => service.Parse("""{ "schemaVersion": 99, "templates": [] }"""));
        Assert.Contains("schema version 99", ex.Message);
    }

    [Fact]
    public void ParseRejectsMissingSchemaVersion()
    {
        var (service, _) = CreatePair();
        var ex = Assert.Throws<TemplatePackException>(() => service.Parse("""{ "templates": [] }"""));
        Assert.Contains("schemaVersion", ex.Message);
    }
}
