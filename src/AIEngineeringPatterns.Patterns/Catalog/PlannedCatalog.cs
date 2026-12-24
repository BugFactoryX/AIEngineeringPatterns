namespace AIEngineeringPatterns.Patterns.Catalog;

public static class PlannedCatalog
{
    private const string ResourceName = "AIEngineeringPatterns.Patterns.Catalog.catalog.json";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = false,
        AllowDuplicateProperties = false,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        Converters = { new JsonStringEnumConverter<PatternStatus>(allowIntegerValues: false) }
    };

    public static PatternCatalog Load()
    {
        using var stream = typeof(PlannedCatalog).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidDataException("The packaged pattern catalog was not found.");
        var catalog = JsonSerializer.Deserialize<CatalogDocument>(stream, JsonOptions)
            ?? throw new InvalidDataException("The packaged pattern catalog is empty.");

        return new PatternCatalog(catalog.Categories, catalog.Patterns);
    }

    private sealed record CatalogDocument(IReadOnlyList<PatternCategory> Categories, IReadOnlyList<PatternDescriptor> Patterns);
}
