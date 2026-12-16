if (args.Length != 0 && args is not ["catalog" or "reference", "stdio" or "http", "initialize" or "discover"])
{
    SystemConsole.Error.WriteLine("Usage: aipatterns-mcp-client [catalog|reference stdio|http initialize|discover]");
    return 2;
}

var target = new McpTarget(
    args.ElementAtOrDefault(0) == "reference" ? McpPeer.Reference : McpPeer.Catalog,
    args.ElementAtOrDefault(1) == "http" ? McpTransport.StreamableHttp : McpTransport.Stdio,
    args.ElementAtOrDefault(2) == "discover" ? McpRevision.Discover : McpRevision.Initialize);
using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(20));
SystemConsole.CancelKeyPress += Cancel;
try
{
    await using var session = await LocalMcpSession.OpenAsync(target, McpAccess.Browse, cancellation.Token);
    var tools = await session.ListToolsAsync(cancellation.Token);
    var resources = await session.ListResourcesAsync(cancellation.Token);
    IReadOnlyList<McpItem> prompts = session.Connection.Prompts ? await session.ListPromptsAsync(cancellation.Token) : [];
    SystemConsole.WriteLine(JsonSerializer.Serialize(new { session.Connection, tools, resources, prompts }));
    return 0;
}
catch (LocalMcpException error)
{
    SystemConsole.Error.WriteLine($"{error.Code}: {error.Message}");
    return 1;
}
catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
{
    SystemConsole.Error.WriteLine("The MCP client was cancelled or reached its deadline.");
    return 130;
}
finally
{
    SystemConsole.CancelKeyPress -= Cancel;
}

void Cancel(object? sender, ConsoleCancelEventArgs args)
{
    args.Cancel = true;
    cancellation.Cancel();
}
