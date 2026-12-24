namespace AIEngineeringPatterns.Core.Tools;

[Flags]
public enum ToolPermission
{
    None = 0,
    CatalogRead = 1,
    ReservationSimulation = 2
}

public enum ToolEffect
{
    ReadOnly,
    SimulatedWrite
}

public sealed record ToolDefinition
{
    public ToolDefinition(string name, string description, JsonElement inputSchema, JsonElement outputSchema,
        ToolPermission permission, ToolEffect effect)
    {
        if (!ToolCall.IsIdentifier(name, 64) || string.IsNullOrWhiteSpace(description) ||
            inputSchema.ValueKind != JsonValueKind.Object || outputSchema.ValueKind != JsonValueKind.Object ||
            permission == ToolPermission.None || !Enum.IsDefined(permission) || !Enum.IsDefined(effect))
        {
            throw new ArgumentException("A tool requires a name, input and output schemas, permission, and effect classification.");
        }

        Signature = new ToolSignature(name, description, inputSchema.Clone());
        OutputSchema = outputSchema.Clone();
        Permission = permission;
        Effect = effect;
    }

    public ToolSignature Signature { get; }

    public JsonElement OutputSchema { get; }

    public ToolPermission Permission { get; }

    public ToolEffect Effect { get; }
}

public sealed record ToolSignature(string Name, string Description, JsonElement InputSchema);

public sealed class ToolOffer
{
    public ToolOffer(IEnumerable<ToolSignature> functions, bool parallel = false)
    {
        ArgumentNullException.ThrowIfNull(functions);
        var names = new HashSet<string>(StringComparer.Ordinal);
        var signatures = new List<ToolSignature>();
        foreach (var function in functions)
        {
            if (function is null || !ToolCall.IsIdentifier(function.Name, 64) || string.IsNullOrWhiteSpace(function.Description) ||
                function.InputSchema.ValueKind != JsonValueKind.Object || !names.Add(function.Name))
            {
                throw new ArgumentException("A tool offer requires unique registered names and valid input schemas.", nameof(functions));
            }

            signatures.Add(function with { InputSchema = function.InputSchema.Clone() });
        }

        Functions = signatures.AsReadOnly();
        Parallel = parallel;
    }

    public IReadOnlyList<ToolSignature> Functions { get; }

    public bool Parallel { get; }
}

public sealed record ToolCall(string Id, string Name, string Arguments, bool HasProviderId = true)
{
    public bool HasValidIdentity() => IsIdentifier(Id, 128) && IsIdentifier(Name, 64);

    internal static bool IsIdentifier(string? value, int length) =>
        value is { Length: > 0 } && value.Length <= length &&
        value.All(character => char.IsAsciiLetterOrDigit(character) || character is '_' or '-');
}

public sealed record ToolInvocation(Guid RunId, string OperationId, int Attempt, McpTarget? Mcp = null);

public enum ToolOutcome
{
    Succeeded,
    TransientFailure,
    Failed
}

public sealed record ToolOutput(JsonElement Data, string? RelatedTarget = null);

public sealed record ToolResponse(ToolOutcome Outcome, ToolOutput? Output = null, RunProblem? Problem = null);

// A registered handler owns its work through completion or cancellation, including async cleanup.
public sealed record ToolBinding(
    string Target, JsonElement Arguments, Func<ToolInvocation, CancellationToken, ValueTask<ToolResponse>> ExecuteAsync);

public interface ITool
{
    ToolDefinition Definition { get; }

    ToolBinding? Bind(JsonElement arguments);

    bool ValidateOutput(JsonElement output);
}

public sealed record ToolApprovalTicket(
    Guid RunId, string OperationId, string Tool, string Target, string ArgumentFingerprint, DateTimeOffset ExpiresAt);

public sealed record ToolApprovalRequest(ToolApprovalTicket Ticket, JsonElement Arguments);

public sealed record ToolApprovalDecision(ToolApprovalTicket Ticket, bool Approved);

// The approval callback observes cancellation and completes after any owned prompt work has stopped.
public delegate ValueTask<ToolApprovalDecision> ToolApprover(ToolApprovalRequest request, CancellationToken cancellationToken);
