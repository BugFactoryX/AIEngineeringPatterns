namespace AIEngineeringPatterns.Patterns;

internal sealed record FixtureExchange(PatternPrompt Prompt, string Reply)
{
    internal bool Matches(ChatRequest request) =>
        request.Tools is null && Prompt.Messages.SequenceEqual(request.Messages) && (Prompt.OutputFormat, request.OutputFormat) switch
        {
            (null, null) or (ChatOutputFormat.JsonObject, ChatOutputFormat.JsonObject) => true,
            (ChatOutputFormat.JsonSchema expected, ChatOutputFormat.JsonSchema actual) =>
                expected.Name == actual.Name && JsonElement.DeepEquals(expected.Schema, actual.Schema),
            _ => false
        };
}

internal sealed record TeachingDemo(PatternScenario Scenario, params FixtureExchange[] Exchanges);
