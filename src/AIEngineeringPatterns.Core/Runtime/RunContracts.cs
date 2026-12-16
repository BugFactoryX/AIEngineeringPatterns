namespace AIEngineeringPatterns.Core.Runtime;

public enum ExecutionMode
{
    Offline,
    Live
}

public enum RunStatus
{
    Succeeded,
    Rejected,
    Failed,
    Cancelled,
    TimedOut,
    Truncated,
    Refused
}

public enum RunProblemCode
{
    PatternNotFound,
    PatternPlanned,
    InvalidConfiguration,
    UnsupportedCapability,
    UnknownCapability,
    BudgetExceeded,
    MissingCredential,
    AuthenticationFailed,
    RateLimited,
    ProviderUnavailable,
    ProviderRejected,
    ProviderCancelled,
    InvalidResponse,
    IncompleteStream,
    UnexpectedToolCall,
    ResponseLimitExceeded,
    Cancelled,
    Timeout,
    Truncated,
    Refused,
    OutputParseFailed,
    OutputSchemaFailed,
    BusinessValidationFailed,
    ToolCallRequired,
    InvalidToolCall,
    InvalidToolArguments,
    ToolNotAllowed,
    ToolApprovalDenied,
    ToolFailed,
    ToolTimedOut,
    InvalidToolResult,
    McpUnavailable,
    McpProtocolError,
    McpProtocolMismatch,
    McpAuthenticationFailed,
    McpAuthorizationFailed,
    McpCapabilityUnavailable,
    CitationValidationFailed,
    MemoryUnavailable,
    MemoryCorrupted,
    MemoryConflict,
    MemoryNotFound,
    MemoryUncertain,
    MemoryCapacityExceeded
}

public sealed record RunProblem(RunProblemCode Code, string Message);

public sealed class ChatProviderException(RunProblemCode code, string message) : Exception(message)
{
    public RunProblemCode Code { get; } = code;
}

public sealed record PriceQuote(decimal InputUsdPerMillion, decimal OutputUsdPerMillion, decimal MaximumUsd, DateOnly AsOf)
{
    internal decimal Estimate(int input, int output)
    {
        return (input / 1_000_000m * InputUsdPerMillion) + (output / 1_000_000m * OutputUsdPerMillion);
    }
}

public sealed record RunLimits(int MaxInputTokens, int MaxOutputTokens, int TimeoutSeconds, PriceQuote? Price = null, int MaxRequests = 1)
{
    public static RunLimits Default { get; } = new(1024, 128, 30, MaxRequests: MaximumRequests);

    public const int MaximumRequests = 3;
    public const int MaximumInputTokens = 8192;
    public const int MaximumOutputTokens = 2048;
    public const int MaximumTimeoutSeconds = 120;

    internal bool IsValid => MaxInputTokens is > 0 and <= MaximumInputTokens &&
        MaxOutputTokens is > 0 and <= MaximumOutputTokens &&
        TimeoutSeconds is > 0 and <= MaximumTimeoutSeconds &&
        MaxRequests is > 0 and <= MaximumRequests &&
        (Price is null || (Price.AsOf != default && Price.MaximumUsd >= 0 &&
            Price.InputUsdPerMillion is >= 0 and <= 1_000_000m && Price.OutputUsdPerMillion is >= 0 and <= 1_000_000m));
}

public sealed record RunConfiguration(
    ExecutionMode Mode, ModelProfile Profile, RunLimits Limits, McpSelection? Mcp = null, string? Question = null,
    bool ShowSources = false, MemorySelection? Memory = null)
{
    public const int MaximumQuestionLength = 240;
}

public sealed record RunAdmission(RunPlan? Plan, RunProblem? Problem);

public sealed record RunMetrics(
    double ElapsedMilliseconds, double? FirstTextMilliseconds, int ResponseChunks,
    int AttemptedRequests, TokenUsage Usage, decimal? EstimatedCostUsd);

public sealed record RunResult(
    Guid RunId, string PatternId, ExecutionMode Mode, ProviderKind Provider, string Model,
    RunStatus Status, string Text, RunProblem? Problem, RunMetrics Metrics, string? ReportedModel,
    ChatOperation Operation, IReadOnlyList<MessageRole> InputRoles, int EstimatedInputTokens, decimal? ReservedUsd,
    IReadOnlyList<RunStep> Steps, JsonElement? Value, ToolRunSummary? Tools = null, McpTarget? Mcp = null);

public sealed class RunPlan
{
    private readonly PatternScenario _scenario;

    internal RunPlan(PatternScenario scenario, RunConfiguration configuration, int estimatedInput, decimal? reservedUsd, McpTarget? mcp)
    {
        _scenario = scenario;
        Configuration = configuration;
        EstimatedInputTokens = estimatedInput;
        ReservedUsd = reservedUsd;
        Mcp = mcp;
    }

    public RunConfiguration Configuration { get; }

    public string PatternId => _scenario.PatternId;

    public string LearningGoal => _scenario.LearningGoal;

    public ChatOperation Operation => _scenario.Operation;

    public int MaxRequests => _scenario.RequestLimit(Configuration);

    public McpTarget? Mcp { get; }

    public McpTransport? RequiredMcpTransport => McpScenario?.RequiredTransport;

    public McpPeer? RequiredMcpPeer => McpScenario?.RequiredPeer;

    internal McpScenario? McpScenario => _scenario.Mcp;

    public ToolLimits? ToolLimits => ToolWorkflow?.Limits;

    public int ToolIterations => ToolWorkflow?.Rounds.Count ?? 0;

    public IReadOnlyList<string> OfferedTools => InitialPrompt.Tools?.Functions.Select(function => function.Name).ToArray() ?? [];

    public string PromptRevision => InitialPrompt.Revision;

    public string PromptFingerprint => InitialPrompt.Fingerprint();

    public IReadOnlyList<MessageRole> MessageRoles => _scenario.Messages.Select(message => message.Role).ToArray();

    public int EstimatedInputTokens { get; }

    public bool HasPreparedInput => PrepareInput is not null;

    public bool IsContextMemory => ContextMemory is not null;

    public decimal? ReservedUsd { get; }

    internal PatternPrompt InitialPrompt => _scenario.InitialPrompt;

    internal PatternWorkflow? Workflow => _scenario.Workflow;

    internal ToolWorkflow? ToolWorkflow => _scenario.ToolWorkflow;

    internal Func<RunConfiguration, CancellationToken, PreparedPattern>? PrepareInput => _scenario.PrepareInput;

    internal ContextMemoryScenario? ContextMemory => _scenario.ContextMemory;
}
