namespace AIEngineeringPatterns.Core.Tools;

public sealed record ToolRound(
    string Stage, ToolOffer Offer, ToolPermission Permissions, IReadOnlyList<string> Targets,
    bool RequiresCall = true, bool FollowRelatedTarget = false, bool Discover = false);

public sealed record ToolLimits(int MaxCalls, int MaxAttempts, int MaxParallelCalls, int TimeoutSeconds, int AttemptsPerCall = 1)
{
    internal bool IsValid => MaxCalls is > 0 and <= 4 && MaxAttempts >= MaxCalls && MaxAttempts <= 6 &&
        MaxParallelCalls is > 0 and <= 2 && MaxParallelCalls <= MaxCalls && AttemptsPerCall is > 0 and <= 2 &&
        TimeoutSeconds is > 0 and <= RunLimits.MaximumTimeoutSeconds;
}

public sealed class ToolWorkflow
{
    public ToolWorkflow(Func<ToolRegistry> createRegistry, IReadOnlyList<ToolRound> rounds, ToolLimits limits,
        RunProblemCode? expectedRejection = null)
    {
        if (!limits.IsValid || rounds.Count is < 1 or >= RunLimits.MaximumRequests || rounds[0].FollowRelatedTarget ||
            rounds.Any(round => string.IsNullOrWhiteSpace(round.Stage) || round.Offer.Functions.Count == 0))
        {
            throw new ArgumentException("A tool workflow requires bounded rounds, offers, and execution limits.");
        }

        CreateRegistry = createRegistry;
        Rounds = Array.AsReadOnly(rounds.Select(round => round with { Targets = Array.AsReadOnly(round.Targets.ToArray()) }).ToArray());
        Limits = limits;
        ExpectedRejection = expectedRejection;
    }

    public IReadOnlyList<ToolRound> Rounds { get; }

    public ToolLimits Limits { get; }

    internal Func<ToolRegistry> CreateRegistry { get; }

    internal RunProblemCode? ExpectedRejection { get; }

    internal int MaxRequests => Rounds.Count + 1;
}

public enum ToolValidation
{
    NotChecked,
    Rejected,
    Valid
}

public enum ToolCallStatus
{
    Succeeded,
    Rejected,
    Deduplicated,
    Failed,
    TimedOut,
    Cancelled
}

public enum ToolApprovalStatus
{
    NotRequired,
    NotRequested,
    Approved,
    Denied
}

public sealed record ToolAttempt(int Number, double ElapsedMilliseconds, ToolCallStatus Status, RunProblemCode? ProblemCode = null);

public sealed record ToolEvent(
    string CallId, string ToolName, string? OperationId, JsonElement? Arguments, ToolValidation Validation,
    ToolApprovalStatus Approval, ToolCallStatus Status, RunProblem? Problem, JsonElement? Result,
    IReadOnlyList<ToolAttempt> Attempts, double ElapsedMilliseconds, bool EffectUncertain = false);

public sealed record ToolRunSummary(int Iterations, int Calls, double ElapsedMilliseconds, IReadOnlyList<ToolEvent> Events)
{
    public int AttemptedExecutions => Events.Sum(item => item.Attempts.Count);
}
