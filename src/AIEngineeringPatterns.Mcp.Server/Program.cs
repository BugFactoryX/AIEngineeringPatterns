if (args is not [var transport, var peerText, var parameter] ||
    !Enum.TryParse<McpPeer>(peerText, ignoreCase: true, out var peer) || !Enum.IsDefined(peer) ||
    !string.Equals(peerText, peer.ToString(), StringComparison.OrdinalIgnoreCase))
{
    SystemConsole.Error.WriteLine("Usage: aipatterns-mcp-server stdio catalog|reference browse|read or http catalog|reference <loopback-port>.");
    return 2;
}

if (transport == "stdio" && parameter is "browse" or "read")
{
    // The host lifetime owns process shutdown and STDIO completion.
    await StdioHost.RunAsync(peer, parameter == "read" ? McpAccess.ReadTool : McpAccess.Browse, CancellationToken.None);
    return 0;
}

if (transport != "http" || !int.TryParse(parameter, NumberStyles.None, CultureInfo.InvariantCulture, out var port))
{
    SystemConsole.Error.WriteLine("Choose the stdio role or a loopback TCP port for HTTP.");
    return 2;
}

try
{
    var browse = Environment.GetEnvironmentVariable("AIPATTERNS_MCP_BROWSE_TOKEN") ?? "";
    var read = Environment.GetEnvironmentVariable("AIPATTERNS_MCP_READ_TOKEN") ?? "";
    // The HTTP host lifetime handles process shutdown after the listener starts.
    await using var host = await LocalMcpHttpHost.StartAsync(peer, new LocalTokens(browse, read), port, TimeSpan.Zero, CancellationToken.None);
    SystemConsole.WriteLine(host.Endpoint.AbsoluteUri);
    await host.WaitForShutdownAsync(CancellationToken.None);
    return 0;
}
catch (ArgumentException error)
{
    SystemConsole.Error.WriteLine(error.Message);
    return 2;
}
