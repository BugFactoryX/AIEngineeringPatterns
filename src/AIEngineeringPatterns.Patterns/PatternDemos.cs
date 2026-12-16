namespace AIEngineeringPatterns.Patterns;

public static class PatternDemos
{
    internal static IReadOnlyList<TeachingDemo> Lessons { get; } =
        [.. PromptEngineering.PromptDemos.Lessons, .. StructuredOutput.StructuredDemos.Lessons];

    public static IReadOnlyList<PatternScenario> Scenarios { get; } = Array.AsReadOnly(
        LlmIntegration.LlmIntegrationDemos.Scenarios.Concat(Lessons.Select(lesson => lesson.Scenario with
        {
            Messages = Array.AsReadOnly(lesson.Scenario.Messages.ToArray())
        })).Concat(ToolDemos.Scenarios).Concat(RagDemos.Scenarios).Concat(MemoryDemos.Scenarios).ToArray());
}

internal sealed record FixtureExchange(PatternPrompt Prompt, string Reply)
{
    internal bool Matches(ChatRequest request) =>
        Prompt.Messages.SequenceEqual(request.Messages) && (Prompt.OutputFormat, request.OutputFormat) switch
        {
            (null, null) or (ChatOutputFormat.JsonObject, ChatOutputFormat.JsonObject) => true,
            (ChatOutputFormat.JsonSchema expected, ChatOutputFormat.JsonSchema actual) =>
                expected.Name == actual.Name && JsonElement.DeepEquals(expected.Schema, actual.Schema),
            _ => false
        };
}

internal sealed record TeachingDemo(PatternScenario Scenario, params FixtureExchange[] Exchanges);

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
