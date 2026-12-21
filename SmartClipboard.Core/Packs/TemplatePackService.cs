using System.Text.Json;
using System.Text.Json.Serialization;
using SmartClipboard.Core.Html;
using SmartClipboard.Core.Templates;

namespace SmartClipboard.Core.Packs;

/// <summary>
/// Exports and imports portable <c>.sctemplates.json</c> Template Packs
/// (schemaVersion 1). Exports can cover all templates, an explicit selection,
/// or a tag filter; imports preview-checklist a subset, resolve id conflicts
/// with <see cref="ImportConflictPolicy"/>, sanitize every HTML body through
/// <see cref="HtmlSanitizationService"/> before persistence, and write the
/// whole batch inside a single SQLite transaction.
/// </summary>
public sealed class TemplatePackService
{
    public const string FileExtension = ".sctemplates.json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly ITemplateRepository _repository;
    private readonly HtmlSanitizationService _sanitizer;

    public TemplatePackService(ITemplateRepository repository, HtmlSanitizationService sanitizer)
    {
        _repository = repository;
        _sanitizer = sanitizer;
    }

    /// <summary>Builds a pack containing the templates matched by <paramref name="filter"/>.</summary>
    public async Task<TemplatePack> BuildPackAsync(
        TemplatePackFilter filter,
        CancellationToken cancellationToken = default)
    {
        var summaries = await _repository.GetSummariesAsync(cancellationToken);
        IEnumerable<TemplateSummary> selected = filter.Mode switch
        {
            TemplatePackFilterMode.SelectedIds => summaries
                .Where(s => filter.Ids.Contains(s.Id, StringComparer.Ordinal)),
            TemplatePackFilterMode.Tags => summaries
                .Where(s => s.Tags.Any(tag => filter.Tags.Contains(tag, StringComparer.OrdinalIgnoreCase))),
            _ => summaries,
        };

        var pack = new TemplatePack
        {
            ExportedUtc = DateTimeOffset.UtcNow,
            AppVersion = typeof(TemplatePackService).Assembly.GetName().Version?.ToString(3) ?? "1.0.0",
        };

        foreach (var summary in selected)
        {
            var record = await _repository.GetByIdAsync(summary.Id, cancellationToken);
            if (record is not null)
            {
                pack.Templates.Add(record);
            }
        }

        return pack;
    }

    /// <summary>Serializes and writes a filtered pack to <paramref name="path"/>.</summary>
    public async Task ExportAsync(
        string path,
        TemplatePackFilter filter,
        CancellationToken cancellationToken = default)
    {
        var pack = await BuildPackAsync(filter, cancellationToken);
        await File.WriteAllTextAsync(path, Serialize(pack), cancellationToken);
    }

    public string Serialize(TemplatePack pack) => JsonSerializer.Serialize(pack, JsonOptions);

    /// <summary>
    /// Parses and validates pack JSON without touching local storage, so the UI
    /// can render its preview checklist first. Throws <see cref="TemplatePackException"/>
    /// with a clear message for malformed or unsupported packs.
    /// </summary>
    public TemplatePack Parse(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            throw new TemplatePackException("The selected file is empty and is not a SmartClipboard template pack.");
        }

        TemplatePack? pack;
        try
        {
            // Reject documents without any schemaVersion property before the
            // DTO default can silently "fill in" a version for foreign JSON.
            using (var document = JsonDocument.Parse(json))
            {
                var hasSchemaVersion = document.RootElement.ValueKind == JsonValueKind.Object
                    && document.RootElement.EnumerateObject()
                        .Any(p => p.NameEquals("schemaVersion") || p.Name.Equals("schemaVersion", StringComparison.OrdinalIgnoreCase));
                if (!hasSchemaVersion)
                {
                    throw new TemplatePackException("The file is not a SmartClipboard template pack (missing schemaVersion).");
                }
            }

            pack = JsonSerializer.Deserialize<TemplatePack>(json, JsonOptions);
        }
        catch (JsonException ex)
        {
            throw new TemplatePackException($"The file is not a valid template pack: {ex.Message}", ex);
        }

        if (pack is null || pack.SchemaVersion <= 0)
        {
            throw new TemplatePackException("The file is not a SmartClipboard template pack (missing schemaVersion).");
        }

        if (pack.SchemaVersion > TemplatePack.CurrentSchemaVersion)
        {
            throw new TemplatePackException(
                $"This template pack uses schema version {pack.SchemaVersion}, which this version of SmartClipboard cannot read. Please update SmartClipboard.");
        }

        return pack;
    }

    public TemplatePack Load(string path) => Parse(File.ReadAllText(path));

    /// <summary>
    /// Imports the checked <paramref name="selectedIds"/> (or every template when
    /// null) from a parsed pack under <paramref name="policy"/>. Every HTML body
    /// is sanitized before persistence and all writes land in one transaction.
    /// </summary>
    public async Task<TemplatePackImportResult> ImportAsync(
        TemplatePack pack,
        ImportConflictPolicy policy = ImportConflictPolicy.KeepBoth,
        IReadOnlyCollection<string>? selectedIds = null,
        CancellationToken cancellationToken = default)
    {
        var existing = (await _repository.GetSummariesAsync(cancellationToken)).ToList();
        var existingIds = existing.Select(s => s.Id).ToHashSet(StringComparer.Ordinal);
        var existingTitles = existing.Select(s => s.Title).ToHashSet(StringComparer.Ordinal);

        var candidates = selectedIds is null
            ? pack.Templates
            : pack.Templates.Where(t => selectedIds.Contains(t.Id, StringComparer.Ordinal)).ToList();

        var toImport = new List<TemplateRecord>();
        var skipped = 0;

        foreach (var candidate in candidates)
        {
            var template = Clone(candidate);
            template.HtmlBody = _sanitizer.Sanitize(template.HtmlBody);

            var idExists = existingIds.Contains(template.Id);
            switch (policy)
            {
                case ImportConflictPolicy.SkipDuplicates when idExists:
                    skipped++;
                    continue;

                case ImportConflictPolicy.KeepBoth when idExists:
                    // The local template stays untouched; the copy gets a fresh
                    // id and, when the title collides too, a clear suffix.
                    template.Id = Guid.NewGuid().ToString("N");
                    if (existingTitles.Contains(template.Title))
                    {
                        template.Title += " (Imported)";
                    }

                    break;
            }

            template.UpdatedUtc = DateTimeOffset.UtcNow;
            toImport.Add(template);
        }

        await _repository.UpsertManyAsync(toImport, cancellationToken);
        return new TemplatePackImportResult(toImport.Count, skipped);
    }

    private static TemplateRecord Clone(TemplateRecord source) => new()
    {
        Id = source.Id,
        Title = source.Title,
        Tags = source.Tags.ToList(),
        PasteMode = source.PasteMode,
        EnableVariables = source.EnableVariables,
        PlainTextPreview = source.PlainTextPreview,
        PlainTextBody = source.PlainTextBody,
        HtmlBody = source.HtmlBody,
        Variables = source.Variables
            .Select(v => new VariableDefinition
            {
                Name = v.Name,
                DefaultValue = v.DefaultValue,
                FieldType = v.FieldType,
                Choices = v.Choices.ToList(),
                IsRequired = v.IsRequired,
            })
            .ToList(),
        IsPinned = source.IsPinned,
        SortOrder = source.SortOrder,
        CreatedUtc = source.CreatedUtc,
        UpdatedUtc = source.UpdatedUtc,
    };
}
