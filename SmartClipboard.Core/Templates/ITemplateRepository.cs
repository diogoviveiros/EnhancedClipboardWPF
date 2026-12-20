namespace SmartClipboard.Core.Templates;

/// <summary>
/// Minimal template persistence contract used by the Template Editor.
/// Extended by the storage-migration-and-sharing change with pin ordering,
/// undoable deletion, and migration entry points.
/// </summary>
public interface ITemplateRepository
{
    /// <summary>Creates the database and schema on first use; safe to call repeatedly.</summary>
    Task InitializeAsync(CancellationToken cancellationToken = default);

    /// <summary>Loads one full template including bodies, or <c>null</c> when missing.</summary>
    Task<TemplateRecord?> GetAsync(string id, CancellationToken cancellationToken = default);

    /// <summary>Lists picker rows without reading HTML/plain-text bodies.</summary>
    Task<IReadOnlyList<TemplateSummary>> ListSummariesAsync(CancellationToken cancellationToken = default);

    /// <summary>Inserts or updates a template atomically and refreshes UpdatedUtc.</summary>
    Task UpsertAsync(TemplateRecord template, CancellationToken cancellationToken = default);
}
