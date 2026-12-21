namespace SmartClipboard.Core.Templates;

/// <summary>
/// Weighted fuzzy search used by the Template Picker: subsequence + substring
/// scoring across Title (highest weight), Tags, and PlainTextPreview, with
/// single-select tag filtering and the pinned-top invariant (every matching
/// pinned card sorts ahead of every unpinned one, <see cref="TemplateSummary.SortOrder"/>
/// as tie-breaker).
/// </summary>
public static class TemplateSearchService
{
    private const double TitleWeight = 3.0;
    private const double TagWeight = 2.0;
    private const double PreviewWeight = 1.0;

    /// <summary>Tag bar value that disables tag filtering.</summary>
    public const string AllTag = "All";

    /// <summary>
    /// Filters <paramref name="templates"/> by fuzzy <paramref name="query"/> (empty
    /// matches everything) and an optional single <paramref name="tag"/>, then orders
    /// pinned-first: score descending inside each group, then SortOrder ascending.
    /// </summary>
    public static IReadOnlyList<TemplateSummary> Search(
        IEnumerable<TemplateSummary> templates,
        string? query,
        string? tag = null)
    {
        ArgumentNullException.ThrowIfNull(templates);

        var q = query?.Trim().ToLowerInvariant() ?? "";
        var tagFilter = tag?.Trim() ?? "";
        var filterByTag = tagFilter.Length > 0
            && !string.Equals(tagFilter, AllTag, StringComparison.OrdinalIgnoreCase);

        var results = new List<(TemplateSummary Template, double Score)>();
        foreach (var template in templates)
        {
            if (filterByTag && !template.Tags.Any(t =>
                    string.Equals(t.Trim(), tagFilter, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            if (q.Length == 0)
            {
                results.Add((template, 0));
                continue;
            }

            var score = ScoreTemplate(template, q);
            if (score > 0)
            {
                results.Add((template, score));
            }
        }

        return results
            .OrderByDescending(r => r.Template.IsPinned)
            .ThenByDescending(r => r.Score)
            .ThenBy(r => r.Template.SortOrder)
            .ThenByDescending(r => r.Template.UpdatedUtc)
            .Select(r => r.Template)
            .ToList();
    }

    /// <summary>Distinct tags across all templates, alphabetically, for the tag bar.</summary>
    public static IReadOnlyList<string> CollectTags(IEnumerable<TemplateSummary> templates)
    {
        ArgumentNullException.ThrowIfNull(templates);
        return templates
            .SelectMany(t => t.Tags)
            .Select(t => t.Trim())
            .Where(t => t.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(t => t, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static double ScoreTemplate(TemplateSummary template, string query)
    {
        var title = ScoreField(template.Title, query) * TitleWeight;
        var tags = template.Tags.Count == 0
            ? 0
            : template.Tags.Max(tag => ScoreField(tag, query)) * TagWeight;
        var preview = ScoreField(template.PlainTextPreview, query) * PreviewWeight;
        return title + tags + preview;
    }

    /// <summary>
    /// Field score in (0, 1]: exact &gt; word-boundary prefix &gt; substring &gt;
    /// subsequence (scaled by match density and start position). Zero means no match.
    /// </summary>
    private static double ScoreField(string field, string query)
    {
        if (string.IsNullOrEmpty(field))
        {
            return 0;
        }

        var text = field.ToLowerInvariant();
        if (text == query)
        {
            return 1.0;
        }

        var index = text.IndexOf(query, StringComparison.Ordinal);
        if (index >= 0)
        {
            var wordBoundary = index == 0 || !char.IsLetterOrDigit(text[index - 1]);
            var positionPenalty = (double)index / text.Length * 0.15;
            return Math.Max(0.01, (wordBoundary ? 0.9 : 0.75) - positionPenalty);
        }

        // Subsequence match: greedy left-to-right, scored by how tightly the
        // characters cluster and how early the match starts.
        var next = 0;
        var first = -1;
        var last = -1;
        for (var i = 0; i < text.Length && next < query.Length; i++)
        {
            if (text[i] == query[next])
            {
                if (first < 0)
                {
                    first = i;
                }

                last = i;
                next++;
            }
        }

        if (next < query.Length)
        {
            return 0;
        }

        var density = (double)query.Length / (last - first + 1);
        var startPenalty = 1.0 - (double)first / text.Length * 0.3;
        return Math.Max(0.01, 0.45 * density * startPenalty);
    }
}
