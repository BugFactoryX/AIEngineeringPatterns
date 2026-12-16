namespace AIEngineeringPatterns.Console;

public static class ApplicationScenarios
{
    public static IReadOnlyList<PatternScenario> All { get; } =
        Array.AsReadOnly(PatternDemos.Scenarios.Concat(McpLessons.Scenarios).ToArray());

    public static IChatProvider Mock(ModelProfile profile) =>
        new DeterministicMockProvider(profile, request => McpLessons.ReplyToLookup(request, profile.Model));
}
