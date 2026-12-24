namespace AIEngineeringPatterns.Mcp.Client;

public sealed record McpConnection(
    string Peer, [property: JsonConverter(typeof(JsonStringEnumConverter<McpTransport>))] McpTransport Transport,
    string RequestedVersion, string NegotiatedVersion, string Server, string ServerVersion,
    string SdkVersion, bool StatefulSession, bool Tools, bool Resources, bool Prompts, double ConnectMilliseconds);

public sealed record McpItem(string Name, string QualifiedId, string Description);

public sealed class LocalMcpException(RunProblemCode code, string message, McpErrorCode? protocolCode = null) : Exception(message)
{
    public RunProblemCode Code { get; } = code;

    public McpErrorCode? ProtocolCode { get; } = protocolCode;
}

public sealed class LocalMcpSession : IAsyncDisposable
{
    internal const string LookupName = "lookup_product";
    internal const string AllowedSku = "KIT-1042";
    internal const string StockPrompt = "explain_stock";
    private const int TextLimit = 2048;
    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan HttpHandshakeTimeout = TimeSpan.FromSeconds(8);
    // STDIO also starts a new .NET process. Cold starts on a busy host can exceed the HTTP handshake budget.
    // Reserve half the default run budget for startup, leaving time for discovery and the actual operation.
    private static readonly TimeSpan StdioHandshakeTimeout = TimeSpan.FromSeconds(15);
    private readonly McpClient _client;
    private readonly McpAccess _access;
    private readonly ITool _lookup = SyntheticInventory.CreateLookup();
    private readonly HttpClient? _http;
    private readonly LocalMcpHttpHost? _host;
    private readonly McpStdioWorker? _worker;
    private readonly TimeSpan _requestTimeout;
    private int _disposed;

    private LocalMcpSession(McpClient client, McpTarget target, McpAccess access, double connectionMilliseconds,
        TimeSpan requestTimeout, HttpClient? http, LocalMcpHttpHost? host, McpStdioWorker? worker)
    {
        _client = client;
        _access = access;
        _http = http;
        _host = host;
        _worker = worker;
        _requestTimeout = requestTimeout;
        Target = target;
        var capabilities = client.ServerCapabilities;
        var server = client.ServerInfo ?? throw new LocalMcpException(RunProblemCode.McpProtocolMismatch, "The peer did not identify itself.");
        Connection = new McpConnection(target.PeerId, target.Transport, target.ProtocolVersion, client.NegotiatedProtocolVersion!,
            server.Name, server.Version, typeof(McpClient).Assembly.GetName().Version!.ToString(3), client.SessionId is not null,
            capabilities?.Tools is not null, capabilities?.Resources is not null, capabilities?.Prompts is not null, connectionMilliseconds);
    }

    public McpTarget Target { get; }

    public McpConnection Connection { get; }

    internal static Tool ValidateLookupOffer(IReadOnlyList<Tool> offer, ITool lookup)
    {
        if (offer is not [var available] || available is null || available.Name != LookupName ||
            !JsonElement.DeepEquals(available.InputSchema, lookup.Definition.Signature.InputSchema) ||
            available.OutputSchema is not { } outputSchema || !JsonElement.DeepEquals(outputSchema, lookup.Definition.OutputSchema))
        {
            throw new LocalMcpException(RunProblemCode.McpProtocolError, "The peer did not advertise the registered tool and schemas.");
        }

        return available;
    }

    internal static JsonElement ValidateLookupResult(CallToolResult result, ITool lookup, string target)
    {
        if (result.IsError == true || result.StructuredContent is not { ValueKind: JsonValueKind.Object } data ||
            Encoding.UTF8.GetByteCount(data.GetRawText()) > TextLimit || !lookup.ValidateOutput(data) ||
            !string.Equals(data.GetProperty("sku").GetString(), target, StringComparison.Ordinal))
        {
            throw InvalidResult();
        }

        return data.Clone();
    }

    private string ResourceUri => $"inventory://{Target.PeerId}/stock-guide";

    public static async Task<LocalMcpSession> OpenAsync(McpTarget target, McpAccess access, CancellationToken cancellationToken)
    {
        Validate(target, access);
        if (target.Transport == McpTransport.Stdio)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var worker = McpStdioWorker.Start(target.PeerId, access);
            try
            {
                return await ConnectAsync(worker.Transport, target, access, DefaultTimeout, null, null, cancellationToken, worker);
            }
            catch
            {
                await worker.DisposeAsync();
                throw;
            }
        }

        var host = await LocalMcpHttpHost.OpenAsync(target.Peer, cancellationToken);
        return await ConnectHttpAsync(host, target, access, DefaultTimeout, ownsHost: true, cancellationToken);
    }

    public static Task<LocalMcpSession> ConnectHttpAsync(LocalMcpHttpHost host, McpTarget target, McpAccess access,
        CancellationToken cancellationToken, TimeSpan? requestTimeout = null) =>
        ConnectHttpAsync(host, target, access, requestTimeout ?? DefaultTimeout, ownsHost: false, cancellationToken);

    public async Task<IReadOnlyList<McpItem>> ListToolsAsync(CancellationToken cancellationToken)
    {
        var tool = await ReadOfferAsync(cancellationToken);
        return [new McpItem(tool.Name, $"{Target.PeerId}/{tool.Name}", BoundedText(tool.Description ?? string.Empty))];
    }

    public async Task<IReadOnlyList<McpItem>> ListResourcesAsync(CancellationToken cancellationToken)
    {
        Require(Connection.Resources);
        var page = await RequestAsync(token => _client.ListResourcesAsync(new ListResourcesRequestParams(), token), cancellationToken);
        if (page.NextCursor is not null || page.Resources is not [var resource] || resource is null ||
            !string.Equals(resource.Uri, ResourceUri, StringComparison.Ordinal))
        {
            throw InvalidResult();
        }

        return [new McpItem(BoundedText(resource.Name), ResourceUri, BoundedText(resource.Description ?? string.Empty))];
    }

    public async Task<string> ReadGuideAsync(CancellationToken cancellationToken)
    {
        Require(Connection.Resources);
        var result = await RequestAsync(token => _client.ReadResourceAsync(new ReadResourceRequestParams { Uri = ResourceUri }, token), cancellationToken);
        return result.Contents is [TextResourceContents text] && string.Equals(text.Uri, ResourceUri, StringComparison.Ordinal)
            ? BoundedText(text.Text)
            : throw InvalidResult();
    }

    public async Task<IReadOnlyList<McpItem>> ListPromptsAsync(CancellationToken cancellationToken)
    {
        Require(Connection.Prompts);
        var page = await RequestAsync(token => _client.ListPromptsAsync(new ListPromptsRequestParams(), token), cancellationToken);
        if (page.NextCursor is not null || page.Prompts is not [var prompt] || prompt is null ||
            !string.Equals(prompt.Name, StockPrompt, StringComparison.Ordinal))
        {
            throw InvalidResult();
        }

        return [new McpItem(prompt.Name, $"{Target.PeerId}/{prompt.Name}", BoundedText(prompt.Description ?? string.Empty))];
    }

    public async Task<string> ReadPromptAsync(CancellationToken cancellationToken)
    {
        Require(Connection.Prompts);
        var result = await RequestAsync(token => _client.GetPromptAsync(new GetPromptRequestParams { Name = StockPrompt }, token), cancellationToken);
        return result.Messages is [{ Role: Role.User, Content: TextContentBlock text }] ? BoundedText(text.Text) : throw InvalidResult();
    }

    public async Task<JsonElement> LookupAsync(string qualifiedTool, JsonElement arguments, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_access != McpAccess.ReadTool || !string.Equals(qualifiedTool, $"{Target.PeerId}/{LookupName}", StringComparison.Ordinal))
        {
            throw new LocalMcpException(RunProblemCode.McpAuthorizationFailed, "The requested tool is outside the client's peer or execution scope.");
        }

        var binding = arguments.ValueKind == JsonValueKind.Object && Encoding.UTF8.GetByteCount(arguments.GetRawText()) <= 1024
            ? _lookup.Bind(arguments) : null;
        if (binding is null)
        {
            throw new LocalMcpException(RunProblemCode.InvalidToolArguments, "The lookup arguments do not match the pinned schema.");
        }

        if (!string.Equals(binding.Target, AllowedSku, StringComparison.Ordinal))
        {
            throw new LocalMcpException(RunProblemCode.McpAuthorizationFailed, "The SKU is outside the client's local tool scope.");
        }

        var available = await ReadOfferAsync(cancellationToken);
        var parameters = new CallToolRequestParams
        {
            Name = available.Name,
            Arguments = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(binding.Arguments)
        };
        var result = await RequestAsync(token => CallLookupAsync(parameters, token), cancellationToken);
        return ValidateLookupResult(result, _lookup, binding.Target);
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        try
        {
            _worker?.CloseInput();
            await _client.DisposeAsync();
        }
        finally
        {
            _http?.Dispose();
            if (_worker is not null)
            {
                await _worker.DisposeAsync();
            }

            if (_host is not null)
            {
                await _host.DisposeAsync();
            }
        }
    }

    // Only the fixed error lesson sends a known-invalid fixture to the owned local server.
    internal Task<CallToolResult> RequestInvalidFixtureAsync(CancellationToken cancellationToken) =>
        RequestAsync(token => _client.CallToolAsync(new CallToolRequestParams
        {
            Name = LookupName,
            Arguments = new Dictionary<string, JsonElement>(StringComparer.Ordinal)
            {
                ["sku"] = JsonSerializer.SerializeToElement(1042)
            }
        }, token), cancellationToken);

    internal Task<CallToolResult> RequestDeniedFixtureAsync(CancellationToken cancellationToken) =>
        RequestAsync(token => _client.CallToolAsync(new CallToolRequestParams
        {
            Name = LookupName,
            Arguments = new Dictionary<string, JsonElement>(StringComparer.Ordinal)
            {
                ["sku"] = JsonSerializer.SerializeToElement(AllowedSku)
            }
        }, token), cancellationToken);

    internal static HttpClient NewLocalHttpClient() => new(new SocketsHttpHandler
    {
        AllowAutoRedirect = false,
        UseProxy = false,
        UseCookies = false,
        ConnectTimeout = DefaultTimeout,
        MaxConnectionsPerServer = 4
    })
    {
        Timeout = Timeout.InfiniteTimeSpan
    };

    private async ValueTask<CallToolResult> CallLookupAsync(CallToolRequestParams parameters, CancellationToken cancellationToken)
    {
        if (Target.Transport != McpTransport.StreamableHttp || Target.Revision != McpRevision.Initialize)
        {
            return await _client.CallToolAsync(parameters, cancellationToken);
        }

        // A legacy POST can be cancelled before the SDK has registered its notification callback.
        var requestId = new RequestId(Guid.NewGuid().ToString("N"));
        try
        {
            return await _client.SendRequestAsync<CallToolRequestParams, CallToolResult>(
                RequestMethods.ToolsCall, parameters, requestId: requestId, cancellationToken: cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            using var notificationTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            try
            {
                await _client.SendNotificationAsync(NotificationMethods.CancelledNotification,
                    new CancelledNotificationParams { RequestId = requestId }, cancellationToken: notificationTimeout.Token);
            }
            catch (Exception error) when (error is McpException or HttpRequestException or IOException or OperationCanceledException or InvalidOperationException)
            {
                // A failed cancellation notification does not replace the original cancellation outcome.
            }

            throw;
        }
    }

    private async Task<Tool> ReadOfferAsync(CancellationToken cancellationToken)
    {
        Require(Connection.Tools);
        var page = await RequestAsync(token => _client.ListToolsAsync(new ListToolsRequestParams(), token), cancellationToken);
        if (page.NextCursor is not null || page.Tools.Count != 1)
        {
            throw InvalidResult();
        }

        return ValidateLookupOffer(page.Tools.ToArray(), _lookup);
    }

    private async Task<T> RequestAsync<T>(Func<CancellationToken, ValueTask<T>> invoke, CancellationToken cancellationToken)
    {
        using var limit = new CancellationTokenSource(_requestTimeout);
        using var combined = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, limit.Token);
        try
        {
            combined.Token.ThrowIfCancellationRequested();
            var result = await invoke(combined.Token);
            combined.Token.ThrowIfCancellationRequested();
            return result;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested && limit.IsCancellationRequested)
        {
            throw new LocalMcpException(RunProblemCode.Timeout, "The local MCP request deadline expired.");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new LocalMcpException(RunProblemCode.McpUnavailable, "The local MCP session stopped during the request.");
        }
        catch (Exception error) when (error is McpException or HttpRequestException or IOException or ObjectDisposedException)
        {
            cancellationToken.ThrowIfCancellationRequested();
            throw MapFailure(error);
        }
    }

    private static async Task<LocalMcpSession> ConnectHttpAsync(LocalMcpHttpHost host, McpTarget target, McpAccess access,
        TimeSpan requestTimeout, bool ownsHost, CancellationToken cancellationToken)
    {
        HttpClient? http = null;
        try
        {
            Validate(target, access);
            if (target.Transport != McpTransport.StreamableHttp || requestTimeout <= TimeSpan.Zero || requestTimeout > TimeSpan.FromSeconds(30))
            {
                throw new ArgumentException("Choose the local Streamable HTTP profile and a bounded request timeout.");
            }

            http = NewLocalHttpClient();
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", host.Credential(access));
            var transport = new HttpClientTransport(new HttpClientTransportOptions
            {
                Endpoint = host.Endpoint,
                TransportMode = HttpTransportMode.StreamableHttp,
                Name = target.PeerId,
                ConnectionTimeout = DefaultTimeout,
                EnableStandaloneGetStream = false,
                MaxReconnectionAttempts = 0
            }, http, ownsHttpClient: false);
            return await ConnectAsync(transport, target, access, requestTimeout, http, ownsHost ? host : null, cancellationToken);
        }
        catch
        {
            http?.Dispose();
            if (ownsHost)
            {
                await host.DisposeAsync();
            }

            throw;
        }
    }

    private static async Task<LocalMcpSession> ConnectAsync(IClientTransport transport, McpTarget target, McpAccess access,
        TimeSpan requestTimeout, HttpClient? http, LocalMcpHttpHost? host, CancellationToken cancellationToken, McpStdioWorker? worker = null)
    {
        var started = Stopwatch.GetTimestamp();
        McpClient? client = null;
        try
        {
            var handshakeTimeout = target.Transport == McpTransport.Stdio ? StdioHandshakeTimeout : HttpHandshakeTimeout;
            client = await McpClient.CreateAsync(transport, new McpClientOptions
            {
                ClientInfo = new Implementation { Name = "aipatterns-local", Version = "1.0.0" },
                ProtocolVersion = target.ProtocolVersion,
                // A shorter discovery probe can trigger a fallback before the pinned peer is ready.
                InitializationTimeout = handshakeTimeout,
                DiscoverProbeTimeout = handshakeTimeout
            }, cancellationToken: cancellationToken);

            if (!string.Equals(client.NegotiatedProtocolVersion, target.ProtocolVersion, StringComparison.Ordinal) ||
                client.ServerInfo is not { Version: "1.0.0" } peer ||
                !string.Equals(peer.Name, $"aipatterns-{target.PeerId}", StringComparison.Ordinal))
            {
                throw new LocalMcpException(RunProblemCode.McpProtocolMismatch, "The negotiated protocol or local server identity did not match the profile.");
            }

            return new LocalMcpSession(client, target, access, Stopwatch.GetElapsedTime(started).TotalMilliseconds, requestTimeout, http, host, worker);
        }
        catch (Exception error)
        {
            if (client is not null)
            {
                await client.DisposeAsync();
            }

            cancellationToken.ThrowIfCancellationRequested();
            if (error is TimeoutException)
            {
                throw new LocalMcpException(RunProblemCode.Timeout, "The SDK initialization deadline expired.");
            }

            if (error is McpException or HttpRequestException or IOException or ObjectDisposedException)
            {
                throw MapFailure(error);
            }

            throw;
        }
    }

    private static void Validate(McpTarget target, McpAccess access)
    {
        if (!Enum.IsDefined(target.Peer) || !Enum.IsDefined(target.Transport) || !Enum.IsDefined(target.Revision) ||
            access is not (McpAccess.Browse or McpAccess.ReadTool))
        {
            throw new LocalMcpException(RunProblemCode.McpAuthorizationFailed, "The peer or its local access profile is unknown.");
        }
    }

    private static LocalMcpException MapFailure(Exception error)
    {
        for (Exception? current = error; current is not null; current = current.InnerException)
        {
            if (current is HttpRequestException http)
            {
                return http.StatusCode switch
                {
                    HttpStatusCode.Unauthorized => new LocalMcpException(RunProblemCode.McpAuthenticationFailed, "The local peer rejected its credential."),
                    HttpStatusCode.Forbidden => new LocalMcpException(RunProblemCode.McpAuthorizationFailed, "The local peer denied this request."),
                    _ => new LocalMcpException(RunProblemCode.McpUnavailable, "The local MCP HTTP connection ended or was unavailable.")
                };
            }

            if (current is McpProtocolException protocol)
            {
                return protocol.ErrorCode switch
                {
                    LocalMcpErrors.ScopeDenied => new LocalMcpException(RunProblemCode.McpAuthorizationFailed, "The local server denied the operation scope.", protocol.ErrorCode),
                    McpErrorCode.UnsupportedProtocolVersion or McpErrorCode.HeaderMismatch =>
                        new LocalMcpException(RunProblemCode.McpProtocolMismatch, "The local peer rejected the requested protocol version.", protocol.ErrorCode),
                    McpErrorCode.InvalidParams => new LocalMcpException(RunProblemCode.InvalidToolArguments, "The local peer rejected the MCP parameters.", protocol.ErrorCode),
                    _ => new LocalMcpException(RunProblemCode.McpProtocolError, "The local peer rejected the MCP request.", protocol.ErrorCode)
                };
            }
        }

        return new LocalMcpException(RunProblemCode.McpUnavailable, "The local MCP session could not be established or was interrupted.");
    }

    private static void Require(bool advertised)
    {
        if (!advertised)
        {
            throw new LocalMcpException(RunProblemCode.McpCapabilityUnavailable, "The peer did not advertise the requested capability.");
        }
    }

    private static string BoundedText(string? value) =>
        value is not null && Encoding.UTF8.GetByteCount(value) <= TextLimit ? value : throw InvalidResult();

    private static LocalMcpException InvalidResult() =>
        new(RunProblemCode.InvalidToolResult, "The peer returned an invalid or oversized result.");
}
