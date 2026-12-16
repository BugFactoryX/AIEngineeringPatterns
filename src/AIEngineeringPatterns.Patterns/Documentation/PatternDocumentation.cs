namespace AIEngineeringPatterns.Patterns.Documentation;

public sealed class PatternDocumentation(PatternCatalog catalog, string applicationDirectory)
{
    private const string IndexFileName = "PATTERN_INDEX.md";
    private const string GuideDirectory = "Docs";
    private const string TitleMarker = "# ";
    private const string SectionMarker = "## ";

    public async Task<PatternGuide> ReadAsync(PatternDescriptor pattern, CancellationToken cancellationToken)
    {
        var directory = Path.Combine(applicationDirectory, GuideDirectory);
        var lines = await File.ReadAllLinesAsync(Path.Combine(directory, IndexFileName), cancellationToken);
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
            var lessonPath = Path.Combine(directory, "patterns", entry.Id + ".md");
            var lessonLines = await File.ReadAllLinesAsync(lessonPath, cancellationToken);
            if (lessonLines.Length == 0 || !string.Equals(lessonLines[0], TitleMarker + entry.Name, StringComparison.Ordinal))
            {
                throw new InvalidDataException($"The packaged guide is missing the '{entry.Name}' title.");
            }

            lesson = ReadContent(lessonLines, 1, lessonLines.Length, entry.Name);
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
        return ReadContent(lines, start + 1, end < 0 ? lines.Length : end, heading);
    }

    private static string ReadContent(string[] lines, int start, int end, string heading)
    {
        var text = string.Join('\n', lines[start..end]).Trim();
        if (text.Length == 0)
        {
            throw new InvalidDataException($"The packaged guide has no content for '{heading}'.");
        }

        return text;
    }
}
