namespace AIEngineeringPatterns.Mcp.Server;

internal static class StdioHost
{
    internal static async Task RunAsync(McpPeer peer, McpAccess access, CancellationToken cancellationToken)
    {
        var builder = Host.CreateApplicationBuilder([]);
        builder.Logging.ClearProviders();
        new LocalMcpContent(peer, access, TimeSpan.Zero).Register(builder.Services).WithStdioServerTransport();
        await builder.Build().RunAsync(cancellationToken);
    }
}
