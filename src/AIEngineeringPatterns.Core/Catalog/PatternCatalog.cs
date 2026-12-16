namespace AIEngineeringPatterns.Core.Catalog;

public sealed class PatternCatalog
{
    private readonly Dictionary<string, PatternCategory> _categoriesById = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, PatternDescriptor> _patternsById = new(StringComparer.OrdinalIgnoreCase);

    public PatternCatalog(IReadOnlyList<PatternCategory> categories, IReadOnlyList<PatternDescriptor> patterns)
    {
        ArgumentNullException.ThrowIfNull(categories);
        ArgumentNullException.ThrowIfNull(patterns);

        if (categories.Count == 0 || patterns.Count == 0)
        {
            throw new ArgumentException("A pattern catalog requires at least one category and one pattern.");
        }

        var categoryNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var category in categories)
        {
            ArgumentNullException.ThrowIfNull(category);
            ValidateIdentity(category.Id, category.Name);
            if (!_categoriesById.TryAdd(category.Id, category) || !categoryNames.Add(category.Name))
            {
                throw new ArgumentException($"Duplicate category '{category.Id}' or name '{category.Name}'.", nameof(categories));
            }
        }

        var patternNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var catalog = new List<PatternDescriptor>(patterns.Count);
        foreach (var pattern in patterns)
        {
            ArgumentNullException.ThrowIfNull(pattern);
            ValidateIdentity(pattern.Id, pattern.Name);
            var entry = ValidatePattern(pattern);
            if (!_patternsById.TryAdd(entry.Id, entry) || !patternNames.Add(entry.Name))
            {
                throw new ArgumentException($"Duplicate pattern '{entry.Id}' or name '{entry.Name}'.", nameof(patterns));
            }

            catalog.Add(entry);
        }

        Categories = Array.AsReadOnly(categories.ToArray());
        Patterns = catalog.AsReadOnly();
    }

    public IReadOnlyList<PatternCategory> Categories { get; }

    public IReadOnlyList<PatternDescriptor> Patterns { get; }

    public PatternCategory? FindCategory(string id) => _categoriesById.GetValueOrDefault(id);

    public PatternDescriptor? FindPattern(string id) => _patternsById.GetValueOrDefault(id);

    public IReadOnlyList<PatternDescriptor> GetPatterns(PatternCategory category)
    {
        return Patterns.Where(pattern => pattern.CategoryIds.Contains(category.Id, StringComparer.Ordinal)).ToArray();
    }

    private PatternDescriptor ValidatePattern(PatternDescriptor pattern)
    {
        ArgumentNullException.ThrowIfNull(pattern.CategoryIds);
        var categoryIds = new HashSet<string>(StringComparer.Ordinal);
        if (!Enum.IsDefined(pattern.Status) || pattern.CategoryIds.Count == 0)
        {
            throw new ArgumentException($"Pattern '{pattern.Id}' needs a valid status and at least one category.");
        }

        foreach (var id in pattern.CategoryIds)
        {
            if (string.IsNullOrEmpty(id) || !_categoriesById.TryGetValue(id, out var category) || category.Id != id || !categoryIds.Add(id))
            {
                throw new ArgumentException($"Pattern '{pattern.Id}' has an unknown or duplicate category '{id}'.");
            }
        }

        return pattern with { CategoryIds = Array.AsReadOnly(pattern.CategoryIds.ToArray()) };
    }

    private static void ValidateIdentity(string id, string name)
    {
        if (string.IsNullOrEmpty(id)
            || id.StartsWith('-')
            || id.EndsWith('-')
            || id.Contains("--", StringComparison.Ordinal)
            || id.Any(character => character is not (>= 'a' and <= 'z' or >= '0' and <= '9' or '-')))
        {
            throw new ArgumentException("Catalog IDs must use lowercase ASCII letters, digits, and single hyphens.", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(name) || name != name.Trim() || name.Any(char.IsControl))
        {
            throw new ArgumentException("Catalog names must be nonempty single-line text without surrounding whitespace.", nameof(name));
        }
    }
}
