namespace AIEngineeringPatterns.Tests;

// Keep the two full catalog runs and the SDK integration cases from competing for child process startup.
// The host configuration tests also change process-wide environment variables.
[CollectionDefinition(LocalHostCollection.Name, DisableParallelization = true)]
public sealed class LocalHostCollection
{
    public const string Name = "Local MCP and CLI integration";

    // The full batch starts multiple independent MCP workers. Each lesson still has its own run deadline.
    // Allow for cold process starts on a busy CI host before cancelling the whole batch.
    internal static readonly TimeSpan OfflineBatchDeadline = TimeSpan.FromMinutes(3);
}
