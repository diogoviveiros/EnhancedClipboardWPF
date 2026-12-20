using SmartClipboard.Core.Templates;

namespace SmartClipboard.Core.Packs;

/// <summary>
/// Envelope of a portable <c>.sctemplates.json</c> Template Pack: versioned so
/// future schema changes can be rejected cleanly instead of half-imported.
/// </summary>
public sealed class TemplatePack
{
    /// <summary>Highest pack schema version this build can read.</summary>
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; set; } = CurrentSchemaVersion;

    public DateTimeOffset ExportedUtc { get; set; } = DateTimeOffset.UtcNow;

    public string AppVersion { get; set; } = "1.0.0";

    public List<TemplateRecord> Templates { get; set; } = new();
}

/// <summary>Which templates an export should contain.</summary>
public enum TemplatePackFilterMode
{
    All,
    SelectedIds,
    Tags,
}

/// <summary>Export filter: everything, an explicit id list, or every template carrying any of the tags.</summary>
public sealed record TemplatePackFilter(TemplatePackFilterMode Mode)
{
    public IReadOnlyList<string> Ids { get; init; } = Array.Empty<string>();

    public IReadOnlyList<string> Tags { get; init; } = Array.Empty<string>();

    public static TemplatePackFilter All { get; } = new(TemplatePackFilterMode.All);
}

/// <summary>How to treat imported templates whose id already exists locally.</summary>
public enum ImportConflictPolicy
{
    /// <summary>Default: keep the local template and save the imported copy under a fresh id.</summary>
    KeepBoth,

    /// <summary>Skip imported templates whose id already exists.</summary>
    SkipDuplicates,

    /// <summary>Replace the local template that matches by id.</summary>
    OverwriteMatching,
}

/// <summary>Counts produced by a pack import.</summary>
public sealed record TemplatePackImportResult(int Imported, int Skipped);

/// <summary>Thrown for malformed, unreadable, or unsupported-schema pack files.</summary>
public sealed class TemplatePackException : Exception
{
    public TemplatePackException(string message)
        : base(message)
    {
    }

    public TemplatePackException(string message, Exception inner)
        : base(message, inner)
    {
    }
}
