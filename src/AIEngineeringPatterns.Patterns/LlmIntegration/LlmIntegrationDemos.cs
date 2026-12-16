namespace AIEngineeringPatterns.Patterns.LlmIntegration;

public static class LlmIntegrationDemos
{
    internal static IReadOnlyList<ChatMessage> FixtureMessages { get; } = Array.AsReadOnly(new[]
    {
        new ChatMessage(MessageRole.System, "Answer in one sentence using the synthetic teaching scenario."),
        new ChatMessage(MessageRole.User, "Explain why least privilege matters.")
    });

    public static IReadOnlyList<PatternScenario> Scenarios { get; } = Array.AsReadOnly(new[]
    {
        new PatternScenario("provider-abstraction",
            "Run the same input through a chat port whose caller has no vendor-specific types.",
            ChatOperation.Completion, FixtureMessages),
        new PatternScenario("model-adapter",
            "Preserve the System and User roles while mapping a provider response to text, finish reason, and usage.",
            ChatOperation.Completion, FixtureMessages),
        new PatternScenario("streaming-responses",
            "Observe ordered text fragments before the terminal event and compare first-text latency with total elapsed time.",
            ChatOperation.Streaming, FixtureMessages)
    });
}
