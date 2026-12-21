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
                    Label = "Your name",
                    DefaultValue = "there",
                    FieldType = VariableFieldType.SingleLine,
                    IsRequired = true,
                },
            },
        };

        await repository.UpsertAsync(template);
        var loaded = await repository.GetByIdAsync(template.Id);

        Assert.NotNull(loaded);
        Assert.Equal(template.Id, loaded.Id);
        Assert.Equal("Support reply", loaded.Title);
        Assert.Equal(new[] { "support", "email" }, loaded.Tags);
        Assert.Equal(PasteMode.RichTextHtml, loaded.PasteMode);
        Assert.True(loaded.EnableVariables);
        Assert.Equal("<p>Hi <span data-sc-var=\"Name\">{{$Name}}</span>, thanks</p>", loaded.HtmlBody);
        Assert.Single(loaded.Variables);
        Assert.Equal("Name", loaded.Variables[0].Name);
        Assert.Equal("Your name", loaded.Variables[0].Label);
        Assert.True(loaded.Variables[0].IsRequired);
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

        var loaded = await repository.GetByIdAsync(template.Id);
        Assert.Equal("After", loaded!.Title);
        Assert.Single(await repository.GetSummariesAsync());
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

        var summaries = await repository.GetSummariesAsync();
        Assert.Single(summaries);
        Assert.Equal("Big", summaries[0].Title);
        Assert.Equal("preview text", summaries[0].PlainTextPreview);

        // TemplateSummary carries no body properties at all by design.
        Assert.Empty(typeof(TemplateSummary).GetProperties()
            .Where(p => p.Name.Contains("Body", StringComparison.Ordinal)));
    }

    [Fact]
    public async Task GetSummariesCarriesVariableCount()
    {
        var repository = CreateRepository();
        await repository.InitializeAsync();

        await repository.UpsertAsync(new TemplateRecord
        {
            Title = "Two vars",
            Variables =
            {
                new VariableDefinition { Name = "Customer Name" },
                new VariableDefinition { Name = "Timezone" },
            },
        });
        await repository.UpsertAsync(new TemplateRecord { Title = "No vars" });
        await repository.UpsertAsync(new TemplateRecord
        {
            Title = "Vars disabled",
            EnableVariables = false,
            Variables = { new VariableDefinition { Name = "Ignored" } },
        });

        var summaries = await repository.GetSummariesAsync();

        Assert.Equal(2, summaries.Single(s => s.Title == "Two vars").VariableCount);
        Assert.Equal(0, summaries.Single(s => s.Title == "No vars").VariableCount);
        Assert.Equal(0, summaries.Single(s => s.Title == "Vars disabled").VariableCount);
    }

    [Fact]
    public async Task GetMissingTemplateReturnsNull()
    {
        var repository = CreateRepository();
        await repository.InitializeAsync();
        Assert.Null(await repository.GetByIdAsync("does-not-exist"));
    }

    [Fact]
    public async Task InitializeEnablesWalAndStampsSchemaVersion()
    {
        var path = TempFilePath("smartclipboard.db");
        var repository = new SqliteTemplateRepository(path);
        await repository.InitializeAsync();

        await using var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={path}");
        await connection.OpenAsync();
        await using var journal = connection.CreateCommand();
        journal.CommandText = "PRAGMA journal_mode;";
        Assert.Equal("wal", (string?)await journal.ExecuteScalarAsync());

        await using var version = connection.CreateCommand();
        version.CommandText = "PRAGMA user_version;";
        Assert.Equal(SqliteTemplateRepository.SchemaVersion, (long)(await version.ExecuteScalarAsync())!);
    }

    [Fact]
    public async Task SummariesStayUnder5MsWithLargeHtmlPayloads()
    {
        var repository = CreateRepository();
        await repository.InitializeAsync();

        // Ten multi-hundred-kilobyte base64 email signatures, per the ADR-0003 scenario.
        for (var i = 0; i < 10; i++)
        {
            await repository.UpsertAsync(new TemplateRecord
            {
                Title = $"Signature {i}",
                PlainTextPreview = $"preview {i}",
                PlainTextBody = new string('x', 100_000),
                HtmlBody = "<p><img src=\"data:image/png;base64," + new string('A', 500_000) + "\"></p>",
            });
        }

        await repository.GetSummariesAsync(); // warm the connection/query plan

        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        var summaries = await repository.GetSummariesAsync();
        stopwatch.Stop();

        Assert.Equal(10, summaries.Count);
        Assert.True(
            stopwatch.ElapsedMilliseconds < 5,
            $"Summary listing took {stopwatch.ElapsedMilliseconds} ms with large HTML payloads stored.");
    }

    [Fact]
    public async Task ReorderingPinnedDoesNotDisturbUnpinnedOrder()
    {
        var repository = CreateRepository();
        await repository.InitializeAsync();

        var pinnedA = new TemplateRecord { Title = "Pinned A", IsPinned = true, SortOrder = 0 };
        var pinnedB = new TemplateRecord { Title = "Pinned B", IsPinned = true, SortOrder = 1 };
        var plainC = new TemplateRecord { Title = "Plain C", SortOrder = 0 };
        var plainD = new TemplateRecord { Title = "Plain D", SortOrder = 1 };
        await repository.UpsertManyAsync(new[] { pinnedA, pinnedB, plainC, plainD });

        // Swap the pinned pair only; unpinned ids are not even passed in.
        await repository.ReorderAsync(new[] { pinnedB.Id, pinnedA.Id });

        var order = (await repository.GetSummariesAsync()).Select(s => s.Title).ToArray();
        Assert.Equal(new[] { "Pinned B", "Pinned A", "Plain C", "Plain D" }, order);

        // Order persists across a fresh repository instance (simulated restart).
        var reopened = new SqliteTemplateRepository(TempFilePath("smartclipboard.db"));
        var afterRestart = (await reopened.GetSummariesAsync()).Select(s => s.Title).ToArray();
        Assert.Equal(new[] { "Pinned B", "Pinned A", "Plain C", "Plain D" }, afterRestart);
    }

    [Fact]
    public async Task SoftDeleteHidesTemplateAndUndoRestoresItIntact()
    {
        var repository = CreateRepository();
        await repository.InitializeAsync();

        var template = new TemplateRecord
        {
            Title = "Accidental delete",
            Tags = new() { "support" },
            IsPinned = true,
            SortOrder = 3,
            PlainTextBody = "plain body",
            HtmlBody = "<p>html body with <img src=\"data:image/png;base64,AAA=\"></p>",
        };
        await repository.UpsertAsync(template);

        await repository.SoftDeleteAsync(template.Id);
        Assert.Empty(await repository.GetSummariesAsync());
        Assert.Null(await repository.GetByIdAsync(template.Id));

        // Undo before the toast expires: everything comes back untouched.
        await repository.RestoreAsync(template.Id);

        var restored = await repository.GetByIdAsync(template.Id);
        Assert.NotNull(restored);
        Assert.Equal("Accidental delete", restored.Title);
        Assert.Equal(new[] { "support" }, restored.Tags);
        Assert.True(restored.IsPinned);
        Assert.Equal(3, restored.SortOrder);
        Assert.Equal("plain body", restored.PlainTextBody);
        Assert.Equal(template.HtmlBody, restored.HtmlBody);
        Assert.Single(await repository.GetSummariesAsync());
    }

    [Fact]
    public async Task StartupPurgePermanentlyRemovesSoftDeletedRows()
    {
        var path = TempFilePath("smartclipboard.db");
        var repository = new SqliteTemplateRepository(path);
        await repository.InitializeAsync();

        var doomed = new TemplateRecord { Title = "Doomed" };
        var kept = new TemplateRecord { Title = "Kept" };
        await repository.UpsertManyAsync(new[] { doomed, kept });
        await repository.SoftDeleteAsync(doomed.Id);

        // Next app startup: the expired Undo toast means the row is gone for good.
        var restarted = new SqliteTemplateRepository(path);
        await restarted.InitializeAsync();

        await using var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={path}");
        await connection.OpenAsync();
        await using var count = connection.CreateCommand();
        count.CommandText = "SELECT COUNT(*) FROM templates WHERE id = $id;";
        count.Parameters.AddWithValue("$id", doomed.Id);
        Assert.Equal(0L, (long)(await count.ExecuteScalarAsync())!);

        Assert.NotNull(await restarted.GetByIdAsync(kept.Id));
    }

    [Fact]
    public async Task InitializeMigratesPreVersionedDatabase()
    {
        var path = TempFilePath("smartclipboard.db");

        // Simulate a spec-002 database: templates table without is_deleted and user_version = 0.
        await using (var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={path}"))
        {
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = """
                CREATE TABLE templates (
                    id TEXT PRIMARY KEY,
                    title TEXT NOT NULL,
                    tags TEXT NOT NULL DEFAULT '[]',
                    paste_mode TEXT NOT NULL,
                    enable_variables INTEGER NOT NULL DEFAULT 1,
                    plain_text_preview TEXT NOT NULL DEFAULT '',
                    plain_text_body TEXT NOT NULL DEFAULT '',
                    html_body TEXT NOT NULL DEFAULT '',
                    variables TEXT NOT NULL DEFAULT '[]',
                    is_pinned INTEGER NOT NULL DEFAULT 0,
                    sort_order INTEGER NOT NULL DEFAULT 0,
                    created_utc TEXT NOT NULL,
                    updated_utc TEXT NOT NULL
                );
                INSERT INTO templates (id, title, paste_mode, created_utc, updated_utc)
                VALUES ('legacy-1', 'Old template', 'RichTextHtml', '2026-01-01T00:00:00+00:00', '2026-01-01T00:00:00+00:00');
                """;
            await command.ExecuteNonQueryAsync();
        }

        var repository = new SqliteTemplateRepository(path);
        await repository.InitializeAsync();

        var summaries = await repository.GetSummariesAsync();
        Assert.Single(summaries);
        Assert.Equal("Old template", summaries[0].Title);
        Assert.NotNull(await repository.GetByIdAsync("legacy-1"));
    }
}
