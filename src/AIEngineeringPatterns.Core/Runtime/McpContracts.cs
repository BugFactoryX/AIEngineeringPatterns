namespace AIEngineeringPatterns.Core.Runtime;

public enum McpPeer
{
    Catalog,
    Reference
}

public enum McpTransport
{
    Stdio,
    StreamableHttp
}

public enum McpRevision
{
    Initialize,
    Discover
}

public sealed record McpSelection(McpPeer? Peer = null, McpTransport? Transport = null, McpRevision? Revision = null);

public sealed record McpTarget(McpPeer Peer, McpTransport Transport, McpRevision Revision)
{
    public const string InitializeVersion = "2025-11-25";
    public const string DiscoverVersion = "2026-07-28";

    public string ProtocolVersion => Revision == McpRevision.Initialize ? InitializeVersion : DiscoverVersion;

    public string PeerId => Peer == McpPeer.Catalog ? "catalog" : "reference";
}

public sealed record McpScenario(McpTarget DefaultTarget,
    Func<McpRunContext, CancellationToken, Task<McpRunOutcome>>? Execute = null,
    McpTransport? RequiredTransport = null, McpPeer? RequiredPeer = null);

public sealed record McpRunContext(Guid RunId, McpTarget Target, DateTimeOffset ExpiresAt, TimeProvider Clock, ToolApprover? Approver);

public sealed record McpRunOutcome(string Text, JsonElement? Evidence = null, RunProblem? Problem = null);
