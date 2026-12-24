namespace AIEngineeringPatterns.Core.Runtime;

public sealed record PatternScenario(
    string PatternId, string LearningGoal, ChatOperation Operation, IReadOnlyList<ChatMessage> Messages,
    string Revision = "v1", string Stage = "response", ChatOutputFormat? OutputFormat = null, PatternWorkflow? Workflow = null,
    ToolWorkflow? ToolWorkflow = null, McpScenario? Mcp = null,
    Func<RunConfiguration, CancellationToken, PreparedPattern>? PrepareInput = null, bool OfflineOnly = false,
    ContextMemoryScenario? ContextMemory = null)
{
    public PatternPrompt InitialPrompt => new(ToolWorkflow?.Rounds[0].Stage ?? Stage, Revision, Messages, OutputFormat, ToolWorkflow?.Rounds[0].Offer);

    internal int RequestLimit(RunConfiguration configuration) => Operation == ChatOperation.LocalMcp ? 0
        : ContextMemory?.RequestLimit(configuration.Memory) ?? ToolWorkflow?.MaxRequests ?? Workflow?.MaxRequests ?? 1;
}

public sealed class PatternRegistry
{
    private readonly Dictionary<string, PatternScenario> _scenarios = new(StringComparer.Ordinal);

    public PatternRegistry(PatternCatalog catalog, IReadOnlyList<PatternScenario> scenarios)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(scenarios);
        Catalog = catalog;
        foreach (var scenario in scenarios)
        {
            if (scenario is null || string.IsNullOrEmpty(scenario.PatternId) || scenario.Messages is null ||
                scenario.Messages.Any(message => message is null))
            {
                throw new ArgumentException("Each runnable scenario requires an ID and a valid message collection.", nameof(scenarios));
            }

            var descriptor = catalog.FindPattern(scenario.PatternId);
            if (descriptor is null || descriptor.Id != scenario.PatternId || descriptor.Status != PatternStatus.Available ||
                (scenario.Operation != ChatOperation.LocalMcp && !scenario.InitialPrompt.IsValid) ||
                scenario.Workflow is { MaxRequests: < 1 or > RunLimits.MaximumRequests } ||
                !Enum.IsDefined(scenario.Operation) || string.IsNullOrWhiteSpace(scenario.LearningGoal) ||
                (scenario.Operation == ChatOperation.ToolCalling) != (scenario.ToolWorkflow is not null) ||
                (scenario.Operation == ChatOperation.LocalMcp) != (scenario.Mcp?.Execute is not null) ||
                (scenario.Mcp is not null && scenario.Operation is not (ChatOperation.LocalMcp or ChatOperation.ToolCalling)) ||
                (scenario.ToolWorkflow is not null && (scenario.Workflow is not null || scenario.OutputFormat is not null)) ||
                (scenario.PrepareInput is not null && (scenario.Operation != ChatOperation.Completion || scenario.Workflow is not null)) ||
                (scenario.ContextMemory is not null && (scenario.Operation != ChatOperation.Completion || !scenario.OfflineOnly ||
                    scenario.PrepareInput is not null || scenario.Workflow is not null)))
            {
                throw new ArgumentException("Each runnable scenario requires a unique Available catalog entry and valid input.", nameof(scenarios));
            }

            var messages = scenario.Messages.Select(message => message.ToolCalls is null ? message : message with
            {
                ToolCalls = Array.AsReadOnly(message.ToolCalls.ToArray())
            }).ToArray();
            if (!_scenarios.TryAdd(scenario.PatternId, scenario with { Messages = Array.AsReadOnly(messages) }))
            {
                throw new ArgumentException("Each runnable scenario requires a unique catalog entry.", nameof(scenarios));
            }
        }

        Available = catalog.Patterns.Where(pattern => pattern.Status == PatternStatus.Available).ToList().AsReadOnly();
        if (Available.Count != _scenarios.Count)
        {
            throw new ArgumentException("Every Available catalog entry must have a runnable scenario.", nameof(scenarios));
        }
    }

    public PatternCatalog Catalog { get; }

    public IReadOnlyList<PatternDescriptor> Available { get; }

    internal PatternScenario? FindScenario(PatternDescriptor descriptor) => _scenarios.GetValueOrDefault(descriptor.Id);
}
