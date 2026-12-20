using SmartClipboard.Core.Storage;
using SmartClipboard.Core.Templates;

namespace SmartClipboard.Core.Tests;

public class SqliteTemplateRepositoryTests : TempDirectoryTestBase
{
    private SqliteTemplateRepository CreateRepository() =>
        new(TempFilePath("smartclipboard.db"));

    [Fact]
    public async Task InitializeCreatesDatabaseWithoutError()
    {
        var repository = CreateRepository();
        await repository.InitializeAsync();
        Assert.True(File.Exists(TempFilePath("smartclipboard.db")));

        // Safe to call repeatedly.
        await repository.InitializeAsync();
    }

    [Fact]
    public async Task UpsertThenGetRoundTripsAllFields()
    {
        var repository = CreateRepository();
        await repository.InitializeAsync();

        var template = new TemplateRecord
        {
            Title = "Support reply",
            Tags = new() { "support", "email" },
            PasteMode = PasteMode.RichTextHtml,
            EnableVariables = true,
            PlainTextPreview = "Hi {{$Name}}",
            PlainTextBody = "Hi {{$Name}}, thanks for reaching out...",
            HtmlBody = "<p>Hi <span data-sc-var=\"Name\">{{$Name}}</span>, thanks</p>",
            Variables =
            {
                new VariableDefinition
                {
                    Name = "Name",
                    DefaultValue = "there",
                    FieldType = VariableFieldType.SingleLine,
                    Required = true,
                },
            },
        };

        await repository.UpsertAsync(template);
        var loaded = await repository.GetAsync(template.Id);

        Assert.NotNull(loaded);
        Assert.Equal(template.Id, loaded.Id);
        Assert.Equal("Support reply", loaded.Title);
        Assert.Equal(new[] { "support", "email" }, loaded.Tags);
        Assert.Equal(PasteMode.RichTextHtml, loaded.PasteMode);
        Assert.True(loaded.EnableVariables);
        Assert.Equal("<p>Hi <span data-sc-var=\"Name\">{{$Name}}</span>, thanks</p>", loaded.HtmlBody);
        Assert.Single(loaded.Variables);
        Assert.Equal("Name", loaded.Variables[0].Name);
        Assert.True(loaded.Variables[0].Required);
    }

    [Fact]
    public async Task UpsertUpdatesExistingRecord()
    {
        var repository = CreateRepository();
        await repository.InitializeAsync();

        var template = new TemplateRecord { Title = "Before" };
        await repository.UpsertAsync(template);
        template.Title = "After";
        await repository.UpsertAsync(template);

        var loaded = await repository.GetAsync(template.Id);
        Assert.Equal("After", loaded!.Title);
        Assert.Single(await repository.ListSummariesAsync());
    }

    [Fact]
    public async Task ListSummariesExcludesBodies()
    {
        var repository = CreateRepository();
        await repository.InitializeAsync();

        await repository.UpsertAsync(new TemplateRecord
        {
            Title = "Big",
            PlainTextPreview = "preview text",
            PlainTextBody = new string('x', 100_000),
            HtmlBody = "<p>" + new string('y', 500_000) + "</p>",
        });

        var summaries = await repository.ListSummariesAsync();
        Assert.Single(summaries);
        Assert.Equal("Big", summaries[0].Title);
        Assert.Equal("preview text", summaries[0].PlainTextPreview);

        // TemplateSummary carries no body properties at all by design.
        Assert.Empty(typeof(TemplateSummary).GetProperties()
            .Where(p => p.Name.Contains("Body", StringComparison.Ordinal)));
    }

    [Fact]
    public async Task GetMissingTemplateReturnsNull()
    {
        var repository = CreateRepository();
        await repository.InitializeAsync();
        Assert.Null(await repository.GetAsync("does-not-exist"));
    }
}
