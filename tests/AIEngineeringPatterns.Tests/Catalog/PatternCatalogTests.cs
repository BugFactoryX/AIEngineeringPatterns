namespace AIEngineeringPatterns.Tests.Catalog;

public sealed class PatternCatalogTests
{
    [Fact]
    public void EmbeddedCatalogMatchesTheApprovedSnapshot()
    {
        var expected = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "Fixtures", "catalog.expected.tsv")).Skip(1);

        var catalog = PlannedCatalog.Load();
        var rows = catalog.Patterns.Select(pattern => string.Join('\t', pattern.Id, pattern.Name, string.Join(',', pattern.CategoryIds),
            pattern.Status.ToString()));

        Assert.Equal(expected, rows);
        Assert.Equal(13, catalog.Categories.Count);
        Assert.Equal(152, catalog.Patterns.Count);
        Assert.Equal(catalog.Patterns.Count, catalog.Patterns.Select(pattern => pattern.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Equal(catalog.Patterns.Count, catalog.Patterns.Select(pattern => pattern.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [Fact]
    public void SharedPatternIsListedInBothCategoriesAndRegisteredOnce()
    {
        var catalog = PlannedCatalog.Load();
        var shared = Assert.Single(catalog.Patterns, pattern => pattern.Id == "prompt-chaining");
        var prompts = Assert.IsType<PatternCategory>(catalog.FindCategory("PROMPT-ENGINEERING"));
        var agents = Assert.IsType<PatternCategory>(catalog.FindCategory("ai-agents"));

        Assert.Contains(shared, catalog.GetPatterns(prompts));
        Assert.Contains(shared, catalog.GetPatterns(agents));
        Assert.Same(shared, catalog.FindPattern("PROMPT-CHAINING"));
    }

    [Fact]
    public void CatalogRejectsDuplicatePatternNamesAndIds()
    {
        var category = new PatternCategory("category", "Category");
        var first = new PatternDescriptor("first", "First", [category.Id], PatternStatus.Planned);

        Assert.Throws<ArgumentException>(() => new PatternCatalog([category], [first, first with { Name = "Another" }]));
        Assert.Throws<ArgumentException>(() => new PatternCatalog([category], [first, first with { Id = "another", Name = "FIRST" }]));
    }

    [Fact]
    public void CatalogRejectsUnknownAndRepeatedCategories()
    {
        var category = new PatternCategory("category", "Category");
        var first = new PatternDescriptor("first", "First", [category.Id, "unknown"], PatternStatus.Planned);

        Assert.Throws<ArgumentException>(() => new PatternCatalog([category], [first]));
        Assert.Throws<ArgumentException>(() => new PatternCatalog([category], [first with { CategoryIds = [category.Id, category.Id] }]));
    }

    [Fact]
    public void CallerCannotModifyTheRegisteredCategoryMembership()
    {
        var category = new PatternCategory("category", "Category");
        string[] categoryIds = [category.Id];
        var catalog = new PatternCatalog([category], [new PatternDescriptor("first", "First", categoryIds, PatternStatus.Planned)]);

        categoryIds[0] = "changed";

        var entry = Assert.Single(catalog.GetPatterns(category));
        Assert.Equal(category.Id, Assert.Single(entry.CategoryIds));
    }
}
