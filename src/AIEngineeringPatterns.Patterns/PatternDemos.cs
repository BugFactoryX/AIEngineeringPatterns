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
