namespace SmartClipboard.Core.Templates;

/// <summary>
/// Template persistence contract: lightweight picker summaries separated from
/// on-demand body loading, atomic upserts, independent pinned/unpinned
/// ordering, and undoable (soft) deletion restored via Undo toasts.
/// </summary>
public interface ITemplateRepository
{
    /// <summary>
    /// Creates the database and schema on first use, applies pending schema
    /// migrations via <c>PRAGMA user_version</c>, and purges expired
    /// soft-deleted rows; safe to call repeatedly.
    /// </summary>
    Task InitializeAsync(CancellationToken cancellationToken = default);

    /// <summary>Loads one full template including bodies, or <c>null</c> when missing or soft-deleted.</summary>
    Task<TemplateRecord?> GetByIdAsync(string id, CancellationToken cancellationToken = default);

    /// <summary>Lists picker rows without reading HTML/plain-text bodies.</summary>
    Task<IReadOnlyList<TemplateSummary>> GetSummariesAsync(CancellationToken cancellationToken = default);

    /// <summary>Inserts or updates a template atomically and refreshes UpdatedUtc.</summary>
    Task UpsertAsync(TemplateRecord template, CancellationToken cancellationToken = default);

    /// <summary>Inserts or updates many templates inside a single SQLite transaction.</summary>
    Task UpsertManyAsync(IReadOnlyList<TemplateRecord> templates, CancellationToken cancellationToken = default);

    /// <summary>
    /// Persists the given display order. Sort order is assigned per pinned /
    /// unpinned group independently, so reordering one group never disturbs the other.
    /// </summary>
    Task ReorderAsync(IReadOnlyList<string> orderedIds, CancellationToken cancellationToken = default);

    /// <summary>Soft-deletes a template so an Undo toast can restore it before it is purged.</summary>
    Task SoftDeleteAsync(string id, CancellationToken cancellationToken = default);

    /// <summary>Restores a soft-deleted template with title, tags, pin state, sort order, and bodies intact.</summary>
    Task RestoreAsync(string id, CancellationToken cancellationToken = default);

    /// <summary>Permanently removes soft-deleted rows (expired Undo windows) and returns the row count.</summary>
    Task<int> PurgeDeletedAsync(CancellationToken cancellationToken = default);
}
