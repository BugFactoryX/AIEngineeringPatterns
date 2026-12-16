namespace AIEngineeringPatterns.Patterns.Documentation;

public sealed class PatternDocumentation(PatternCatalog catalog, string applicationDirectory)
{
    private const string IndexFileName = "PATTERN_INDEX.md";
    private const string SectionMarker = "## ";

    public async Task<PatternGuide> ReadAsync(PatternDescriptor pattern, CancellationToken cancellationToken)
    {
        var path = Path.Combine(applicationDirectory, "Docs", IndexFileName);
        var lines = await File.ReadAllLinesAsync(path, cancellationToken);
        var sections = new List<PatternGuideSection>(pattern.CategoryIds.Count);
        foreach (var categoryId in pattern.CategoryIds)
        {
            var category = catalog.FindCategory(categoryId)
                ?? throw new InvalidDataException($"Pattern category '{categoryId}' was not found.");
            sections.Add(new PatternGuideSection(category, ReadSection(lines, category.Name)));
        }

        string? lesson = null;
        if (catalog.FindPattern(pattern.Id) is { Status: PatternStatus.Available } entry)
        {
            var directory = Path.Combine(applicationDirectory, "Docs", "patterns");
            var grouped = entry.CategoryIds.FirstOrDefault(id => id is "prompt-engineering" or "structured-output" or "tool-calling" or
                "model-context-protocol" or "retrieval-augmented-generation" or "context-and-memory");
            lesson = grouped is null
                ? await File.ReadAllTextAsync(Path.Combine(directory, entry.Id + ".md"), cancellationToken)
                : ReadSection(await File.ReadAllLinesAsync(Path.Combine(directory, grouped + ".md"), cancellationToken), entry.Name);
        }

        return new PatternGuide(pattern, sections.AsReadOnly(), lesson);
    }

    private static string ReadSection(string[] lines, string heading)
    {
        var start = Array.IndexOf(lines, SectionMarker + heading);
        if (start < 0)
        {
            throw new InvalidDataException($"The packaged guide is missing the '{heading}' section.");
        }

        var end = Array.FindIndex(lines, start + 1, line => line.StartsWith(SectionMarker, StringComparison.Ordinal));
        var text = string.Join('\n', lines[(start + 1)..(end < 0 ? lines.Length : end)]).Trim();
        if (text.Length == 0)
        {
            throw new InvalidDataException($"The packaged guide has no content for '{heading}'.");
        }

        return text;
    }
}
