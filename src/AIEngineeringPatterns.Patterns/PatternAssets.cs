namespace AIEngineeringPatterns.Patterns;

internal static class PatternAssets
{
    internal static string Read(string resource)
    {
        var name = $"AIEngineeringPatterns.Patterns.{resource}";
        using var stream = typeof(PatternAssets).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidDataException($"Missing packaged pattern asset '{name}'.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().ReplaceLineEndings("\n").TrimEnd();
    }
}
