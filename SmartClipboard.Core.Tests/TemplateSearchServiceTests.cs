using SmartClipboard.Core.Templates;

namespace SmartClipboard.Core.Tests;

public sealed class TemplateSearchServiceTests
{
    private static TemplateSummary Make(
        string id,
        string title,
        string preview = "",
        string[]? tags = null,
        bool pinned = false,
        int sortOrder = 0) =>
        new()
        {
            Id = id,
            Title = title,
            PlainTextPreview = preview,
            Tags = (tags ?? Array.Empty<string>()).ToList(),
            IsPinned = pinned,
            SortOrder = sortOrder,
        };

    [Fact]
    public void EmptyQuery_ReturnsEverythingPinnedFirstSortedBySortOrder()
    {
        var templates = new[]
        {
            Make("u2", "Unpinned two", sortOrder: 1),
            Make("p2", "Pinned two", pinned: true, sortOrder: 5),
            Make("u1", "Unpinned one", sortOrder: 0),
            Make("p1", "Pinned one", pinned: true, sortOrder: 2),
        };

        var result = TemplateSearchService.Search(templates, "");

        Assert.Equal(new[] { "p1", "p2", "u1", "u2" }, result.Select(t => t.Id));
    }

    [Fact]
    public void WhitespaceQuery_IsTreatedAsEmpty()
    {
        var templates = new[] { Make("a", "Alpha"), Make("b", "Beta") };

        var result = TemplateSearchService.Search(templates, "   ");

        Assert.Equal(2, result.Count);
    }

    [Fact]
    public void TitleMatch_RanksAboveTagAndPreviewMatches()
    {
        var templates = new[]
        {
            Make("preview", "Weekly report", preview: "contains the word init somewhere"),
            Make("tag", "Standup notes", tags: new[] { "init" }),
            Make("title", "Init email", preview: "Hi customer"),
        };

        var result = TemplateSearchService.Search(templates, "init");

        Assert.Equal(new[] { "title", "tag", "preview" }, result.Select(t => t.Id));
    }

    [Fact]
    public void SubstringMatch_RanksAboveSubsequenceMatch()
    {
        var templates = new[]
        {
            Make("subseq", "a i n it", preview: ""),   // "init" only as scattered subsequence
            Make("substr", "initial setup", preview: ""), // "init" as leading substring
        };

        var result = TemplateSearchService.Search(templates, "init");

        Assert.Equal(new[] { "substr", "subseq" }, result.Select(t => t.Id));
    }

    [Fact]
    public void NonMatchingTemplates_AreExcluded()
    {
        var templates = new[]
        {
            Make("keep", "Invoice template", preview: "Dear {{$Customer}}"),
            Make("drop", "Out of office", preview: "On vacation until Monday"),
        };

        var result = TemplateSearchService.Search(templates, "invo");

        Assert.Equal(new[] { "keep" }, result.Select(t => t.Id));
    }

    [Fact]
    public void Search_IsCaseInsensitive()
    {
        var templates = new[] { Make("a", "Outlook Signature", preview: "Best REGARDS") };

        var lower = TemplateSearchService.Search(templates, "signature");
        var upper = TemplateSearchService.Search(templates, "SIGNATURE");
        var mixed = TemplateSearchService.Search(templates, "regArds");

        Assert.Single(lower);
        Assert.Single(upper);
        Assert.Single(mixed);
    }

    [Fact]
    public void TagFilter_NarrowsToSingleTag()
    {
        var templates = new[]
        {
            Make("s1", "Ticket reply", tags: new[] { "Support" }),
            Make("s2", "Refund note", tags: new[] { "Support", "Billing" }),
            Make("m1", "Sales intro", tags: new[] { "Sales" }),
            Make("none", "Blank snippet"),
        };

        var support = TemplateSearchService.Search(templates, "", "Support");
        var billing = TemplateSearchService.Search(templates, "", "Billing");
        var all = TemplateSearchService.Search(templates, "", TemplateSearchService.AllTag);

        Assert.Equal(new[] { "s1", "s2" }, support.Select(t => t.Id));
        Assert.Equal(new[] { "s2" }, billing.Select(t => t.Id));
        Assert.Equal(4, all.Count);
    }

    [Fact]
    public void TagFilterCombinesWithQuery()
    {
        var templates = new[]
        {
            Make("s", "Init reply", tags: new[] { "Support" }),
            Make("x", "Init intro", tags: new[] { "Sales" }),
        };

        var result = TemplateSearchService.Search(templates, "init", "support");

        Assert.Equal(new[] { "s" }, result.Select(t => t.Id));
    }

    [Fact]
    public void PinnedTopInvariant_LowScoringPinnedBeatsHighScoringUnpinned()
    {
        var templates = new[]
        {
            Make("strong", "init init init", sortOrder: 9),
            Make("weak", "Nothing alike: i-nit", pinned: true, sortOrder: 0),
        };

        var result = TemplateSearchService.Search(templates, "init");

        Assert.Equal(new[] { "weak", "strong" }, result.Select(t => t.Id));
    }

    [Fact]
    public void EqualScores_FallBackToSortOrder()
    {
        var templates = new[]
        {
            Make("late", "Greeting", sortOrder: 7),
            Make("early", "Greeting", sortOrder: 2),
        };

        var result = TemplateSearchService.Search(templates, "greeting");

        Assert.Equal(new[] { "early", "late" }, result.Select(t => t.Id));
    }

    [Fact]
    public void CollectTags_DeduplicatesAndSorts()
    {
        var templates = new[]
        {
            Make("a", "A", tags: new[] { "support", "Billing" }),
            Make("b", "B", tags: new[] { "Support", "Sales" }),
            Make("c", "C", tags: new[] { " " }),
        };

        var tags = TemplateSearchService.CollectTags(templates);

        Assert.Equal(new[] { "Billing", "Sales", "support" }, tags);
    }
}
