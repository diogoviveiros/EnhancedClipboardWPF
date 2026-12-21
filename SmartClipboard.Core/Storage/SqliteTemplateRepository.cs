using System.Text.Json;
using Microsoft.Data.Sqlite;
using SmartClipboard.Core.Templates;

namespace SmartClipboard.Core.Storage;

/// <summary>
/// SQLite-backed <see cref="ITemplateRepository"/> at
/// <c>%LocalAppData%\SmartClipboard\smartclipboard.db</c> (ADR-0003). WAL mode
/// gives atomic writes, <c>PRAGMA user_version</c> drives forward-compatible
/// schema migrations, and <c>auto_vacuum = INCREMENTAL</c> reclaims space after
/// soft-deleted templates with large base64 signatures are purged on startup.
/// Summaries deliberately never read the body columns so the Template Picker
/// stays under 5 ms regardless of stored payload size.
/// </summary>
public sealed class SqliteTemplateRepository : ITemplateRepository
{
    public const string DirectoryName = "SmartClipboard";
    public const string FileName = "smartclipboard.db";

    /// <summary>Schema version stamped into <c>PRAGMA user_version</c>.</summary>
    public const int SchemaVersion = 1;

    private const string CreateSchemaSql = """
        CREATE TABLE IF NOT EXISTS templates (
            id                TEXT PRIMARY KEY,
            title             TEXT NOT NULL,
            tags              TEXT NOT NULL DEFAULT '[]',
            paste_mode        TEXT NOT NULL,
            enable_variables  INTEGER NOT NULL DEFAULT 1,
            plain_text_preview TEXT NOT NULL DEFAULT '',
            plain_text_body   TEXT NOT NULL DEFAULT '',
            html_body         TEXT NOT NULL DEFAULT '',
            variables         TEXT NOT NULL DEFAULT '[]',
            is_pinned         INTEGER NOT NULL DEFAULT 0,
            sort_order        INTEGER NOT NULL DEFAULT 0,
            is_deleted        INTEGER NOT NULL DEFAULT 0,
            created_utc       TEXT NOT NULL,
            updated_utc       TEXT NOT NULL
        );
        CREATE INDEX IF NOT EXISTS idx_templates_picker
            ON templates (is_deleted, is_pinned DESC, sort_order ASC);
        """;

    private const string UpsertSql = """
        INSERT INTO templates (id, title, tags, paste_mode, enable_variables,
            plain_text_preview, plain_text_body, html_body, variables,
            is_pinned, sort_order, is_deleted, created_utc, updated_utc)
        VALUES ($id, $title, $tags, $pasteMode, $enableVariables,
            $preview, $plainBody, $htmlBody, $variables,
            $pinned, $sortOrder, $deleted, $createdUtc, $updatedUtc)
        ON CONFLICT(id) DO UPDATE SET
            title = excluded.title,
            tags = excluded.tags,
            paste_mode = excluded.paste_mode,
            enable_variables = excluded.enable_variables,
            plain_text_preview = excluded.plain_text_preview,
            plain_text_body = excluded.plain_text_body,
            html_body = excluded.html_body,
            variables = excluded.variables,
            is_pinned = excluded.is_pinned,
            sort_order = excluded.sort_order,
            is_deleted = excluded.is_deleted,
            updated_utc = excluded.updated_utc;
        """;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() },
    };

    private readonly string _dbPath;

    public SqliteTemplateRepository()
        : this(DefaultDbPath)
    {
    }

    /// <summary>Test/advanced overload allowing an isolated database file.</summary>
    public SqliteTemplateRepository(string dbPath) => _dbPath = dbPath;

    public static string DefaultDbPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        DirectoryName,
        FileName);

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        var directory = Path.GetDirectoryName(_dbPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await using var connection = await OpenConnectionAsync(cancellationToken);

        // auto_vacuum must be set before the first table is created to take
        // effect on a fresh database; on pre-versioning databases it only
        // applies after the explicit VACUUM in the v0 -> v1 migration below.
        await using (var autoVacuum = connection.CreateCommand())
        {
            autoVacuum.CommandText = "PRAGMA auto_vacuum = INCREMENTAL;";
            await autoVacuum.ExecuteNonQueryAsync(cancellationToken);
        }

        if (await GetUserVersionAsync(connection, cancellationToken) == 0)
        {
            if (await TableExistsAsync(connection, cancellationToken))
            {
                // Database created before schema versioning (spec 0002): add
                // the soft-delete column and picker index, then VACUUM once so
                // incremental auto-vacuum becomes active.
                await using var migrate = connection.CreateCommand();
                migrate.CommandText = """
                    ALTER TABLE templates ADD COLUMN is_deleted INTEGER NOT NULL DEFAULT 0;
                    """;
                await migrate.ExecuteNonQueryAsync(cancellationToken);
                await using var index = connection.CreateCommand();
                index.CommandText = """
                    CREATE INDEX IF NOT EXISTS idx_templates_picker
                        ON templates (is_deleted, is_pinned DESC, sort_order ASC);
                    """;
                await index.ExecuteNonQueryAsync(cancellationToken);
                await using var vacuum = connection.CreateCommand();
                vacuum.CommandText = "VACUUM;";
                await vacuum.ExecuteNonQueryAsync(cancellationToken);
            }
            else
            {
                await using var create = connection.CreateCommand();
                create.CommandText = CreateSchemaSql;
                await create.ExecuteNonQueryAsync(cancellationToken);
            }

            await using var version = connection.CreateCommand();
            version.CommandText = $"PRAGMA user_version = {SchemaVersion};";
            await version.ExecuteNonQueryAsync(cancellationToken);
        }

        // Startup purge: soft-deleted rows are only undoable while their toast
        // is alive inside one session, so anything still soft-deleted at
        // startup has expired and is removed for good.
        await PurgeDeletedAsync(connection, cancellationToken);
    }

    public async Task<TemplateRecord?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT * FROM templates WHERE id = $id AND is_deleted = 0;
            """;
        command.Parameters.AddWithValue("$id", id);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadRecord(reader) : null;
    }

    public async Task<IReadOnlyList<TemplateSummary>> GetSummariesAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        // Deliberately excludes html_body/plain_text_body so listing stays fast
        // even with multi-hundred-kilobyte base64 signatures stored. The small
        // variables JSON is read only to count definitions for the card badge.
        command.CommandText = """
            SELECT id, title, tags, paste_mode, enable_variables,
                   plain_text_preview, is_pinned, sort_order, updated_utc, variables
            FROM templates
            WHERE is_deleted = 0
            ORDER BY is_pinned DESC, sort_order ASC, updated_utc DESC;
            """;

        var summaries = new List<TemplateSummary>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            summaries.Add(new TemplateSummary
            {
                Id = reader.GetString(0),
                Title = reader.GetString(1),
                Tags = DeserializeList(reader.GetString(2)),
                PasteMode = ParsePasteMode(reader.GetString(3)),
                EnableVariables = reader.GetInt64(4) != 0,
                PlainTextPreview = reader.GetString(5),
                IsPinned = reader.GetInt64(6) != 0,
                SortOrder = (int)reader.GetInt64(7),
                UpdatedUtc = DateTimeOffset.Parse(reader.GetString(8)),
                VariableCount = reader.GetInt64(4) != 0 ? DeserializeVariables(reader.GetString(9)).Count : 0,
            });
        }

        return summaries;
    }

    public async Task UpsertAsync(TemplateRecord template, CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = UpsertSql;
        AddUpsertParameters(command, template);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task UpsertManyAsync(IReadOnlyList<TemplateRecord> templates, CancellationToken cancellationToken = default)
    {
        if (templates.Count == 0)
        {
            return;
        }

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var transaction = connection.BeginTransaction();
        foreach (var template in templates)
        {
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = UpsertSql;
            AddUpsertParameters(command, template);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        transaction.Commit();
    }

    public async Task ReorderAsync(IReadOnlyList<string> orderedIds, CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var transaction = connection.BeginTransaction();

        // Sort order restarts at 0 inside each group, so the pinned group can
        // be reordered without touching any unpinned row (and vice versa).
        var pinnedCount = 0;
        var unpinnedCount = 0;
        foreach (var id in orderedIds)
        {
            await using var lookup = connection.CreateCommand();
            lookup.Transaction = transaction;
            lookup.CommandText = "SELECT is_pinned FROM templates WHERE id = $id AND is_deleted = 0;";
            lookup.Parameters.AddWithValue("$id", id);
            var pinned = (long?)await lookup.ExecuteScalarAsync(cancellationToken) == 1;

            await using var update = connection.CreateCommand();
            update.Transaction = transaction;
            update.CommandText = "UPDATE templates SET sort_order = $sortOrder WHERE id = $id;";
            update.Parameters.AddWithValue("$sortOrder", pinned ? pinnedCount++ : unpinnedCount++);
            update.Parameters.AddWithValue("$id", id);
            await update.ExecuteNonQueryAsync(cancellationToken);
        }

        transaction.Commit();
    }

    public async Task SoftDeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "UPDATE templates SET is_deleted = 1 WHERE id = $id;";
        command.Parameters.AddWithValue("$id", id);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task RestoreAsync(string id, CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        // Only the flag flips, so title, tags, pin state, sort order, and both
        // bodies come back exactly as they were before the delete.
        command.CommandText = "UPDATE templates SET is_deleted = 0 WHERE id = $id;";
        command.Parameters.AddWithValue("$id", id);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<int> PurgeDeletedAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenConnectionAsync(cancellationToken);
        return await PurgeDeletedAsync(connection, cancellationToken);
    }

    private static async Task<int> PurgeDeletedAsync(SqliteConnection connection, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM templates WHERE is_deleted = 1;";
        var purged = await command.ExecuteNonQueryAsync(cancellationToken);
        if (purged > 0)
        {
            await using var vacuum = connection.CreateCommand();
            vacuum.CommandText = "PRAGMA incremental_vacuum;";
            await vacuum.ExecuteNonQueryAsync(cancellationToken);
        }

        return purged;
    }

    private async Task<SqliteConnection> OpenConnectionAsync(CancellationToken cancellationToken)
    {
        var connection = new SqliteConnection($"Data Source={_dbPath}");
        await connection.OpenAsync(cancellationToken);
        await using (var pragma = connection.CreateCommand())
        {
            // WAL is persistent per database; re-asserting is cheap and keeps
            // every connection honest even against older database files.
            pragma.CommandText = "PRAGMA journal_mode = WAL;";
            await pragma.ExecuteScalarAsync(cancellationToken);
        }

        return connection;
    }

    private static async Task<long> GetUserVersionAsync(SqliteConnection connection, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA user_version;";
        return (long)(await command.ExecuteScalarAsync(cancellationToken) ?? 0L);
    }

    private static async Task<bool> TableExistsAsync(SqliteConnection connection, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'templates';";
        return (long)(await command.ExecuteScalarAsync(cancellationToken) ?? 0L) > 0;
    }

    private static void AddUpsertParameters(SqliteCommand command, TemplateRecord template)
    {
        command.Parameters.AddWithValue("$id", template.Id);
        command.Parameters.AddWithValue("$title", template.Title);
        command.Parameters.AddWithValue("$tags", JsonSerializer.Serialize(template.Tags, JsonOptions));
        command.Parameters.AddWithValue("$pasteMode", template.PasteMode.ToString());
        command.Parameters.AddWithValue("$enableVariables", template.EnableVariables ? 1 : 0);
        command.Parameters.AddWithValue("$preview", template.PlainTextPreview);
        command.Parameters.AddWithValue("$plainBody", template.PlainTextBody);
        command.Parameters.AddWithValue("$htmlBody", template.HtmlBody);
        command.Parameters.AddWithValue("$variables", JsonSerializer.Serialize(template.Variables, JsonOptions));
        command.Parameters.AddWithValue("$pinned", template.IsPinned ? 1 : 0);
        command.Parameters.AddWithValue("$sortOrder", template.SortOrder);
        command.Parameters.AddWithValue("$deleted", 0);
        command.Parameters.AddWithValue("$createdUtc", template.CreatedUtc.ToString("o"));
        command.Parameters.AddWithValue("$updatedUtc", template.UpdatedUtc.ToString("o"));
    }

    private static TemplateRecord ReadRecord(SqliteDataReader reader) => new()
    {
        Id = reader.GetString(reader.GetOrdinal("id")),
        Title = reader.GetString(reader.GetOrdinal("title")),
        Tags = DeserializeList(reader.GetString(reader.GetOrdinal("tags"))),
        PasteMode = ParsePasteMode(reader.GetString(reader.GetOrdinal("paste_mode"))),
        EnableVariables = reader.GetInt64(reader.GetOrdinal("enable_variables")) != 0,
        PlainTextPreview = reader.GetString(reader.GetOrdinal("plain_text_preview")),
        PlainTextBody = reader.GetString(reader.GetOrdinal("plain_text_body")),
        HtmlBody = reader.GetString(reader.GetOrdinal("html_body")),
        Variables = DeserializeVariables(reader.GetString(reader.GetOrdinal("variables"))),
        IsPinned = reader.GetInt64(reader.GetOrdinal("is_pinned")) != 0,
        SortOrder = (int)reader.GetInt64(reader.GetOrdinal("sort_order")),
        CreatedUtc = DateTimeOffset.Parse(reader.GetString(reader.GetOrdinal("created_utc"))),
        UpdatedUtc = DateTimeOffset.Parse(reader.GetString(reader.GetOrdinal("updated_utc"))),
    };

    private static List<string> DeserializeList(string json) =>
        JsonSerializer.Deserialize<List<string>>(json) ?? new();

    private static List<VariableDefinition> DeserializeVariables(string json) =>
        JsonSerializer.Deserialize<List<VariableDefinition>>(json, JsonOptions) ?? new();

    private static PasteMode ParsePasteMode(string value) =>
        Enum.TryParse<PasteMode>(value, out var mode) ? mode : PasteMode.RichTextHtml;
}
