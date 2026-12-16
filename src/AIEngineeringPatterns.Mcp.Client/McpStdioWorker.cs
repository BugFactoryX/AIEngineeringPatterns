namespace AIEngineeringPatterns.Mcp.Client;

internal sealed class McpStdioWorker : IAsyncDisposable
{
    private readonly Process _process;
    private readonly Stream _serverInput;
    private readonly Stream _serverOutput;
    private readonly Stream _serverError;
    private readonly Task _stderrDrain;

    private McpStdioWorker(Process process)
    {
        _process = process;
        _serverInput = process.StandardInput.BaseStream;
        _serverOutput = process.StandardOutput.BaseStream;
        _serverError = process.StandardError.BaseStream;
        _stderrDrain = _serverError.CopyToAsync(Stream.Null);
        Transport = new StreamClientTransport(_serverInput, _serverOutput);
    }

    internal IClientTransport Transport { get; }

    internal static McpStdioWorker Start(string peerId, McpAccess access)
    {
        var server = typeof(LocalMcpHttpHost).Assembly.Location;
        var muxer = Path.GetFullPath(Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), "..", "..", "..",
            OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet"));
        if (!File.Exists(server) || !File.Exists(Path.ChangeExtension(server, ".runtimeconfig.json")) || !File.Exists(muxer))
        {
            throw new LocalMcpException(RunProblemCode.McpUnavailable, "The packaged .NET MCP server could not be located.");
        }

        // Own the child directly. The SDK still reads and writes all MCP messages over the STDIO streams.
        var start = new ProcessStartInfo(muxer)
        {
            WorkingDirectory = Path.GetDirectoryName(server),
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardInputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)
        };
        start.Environment.Clear();
        foreach (var (name, value) in StdioClientTransportOptions.GetDefaultEnvironmentVariables())
        {
            start.Environment[name] = value;
        }

        start.ArgumentList.Add(server);
        start.ArgumentList.Add("stdio");
        start.ArgumentList.Add(peerId);
        start.ArgumentList.Add(access == McpAccess.Browse ? "browse" : "read");

        try
        {
            var process = Process.Start(start) ?? throw new LocalMcpException(RunProblemCode.McpUnavailable, "The packaged process did not start.");
            return new McpStdioWorker(process);
        }
        catch (System.ComponentModel.Win32Exception)
        {
            throw new LocalMcpException(RunProblemCode.McpUnavailable, "The packaged MCP process could not start.");
        }
    }

    internal void CloseInput() => _serverInput.Dispose();

    public async ValueTask DisposeAsync()
    {
        try
        {
            CloseInput();
            var exited = _process.WaitForExitAsync();
            try
            {
                await exited.WaitAsync(TimeSpan.FromSeconds(2));
            }
            catch (TimeoutException)
            {
                if (!_process.HasExited)
                {
                    _process.Kill();
                }

                await exited;
            }

            await _stderrDrain;
        }
        finally
        {
            _serverOutput.Dispose();
            _serverError.Dispose();
            _process.Dispose();
        }
    }
}
