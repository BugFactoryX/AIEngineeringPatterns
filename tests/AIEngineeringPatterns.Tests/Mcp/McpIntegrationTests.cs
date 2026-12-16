namespace AIEngineeringPatterns.Tests.Mcp;

public sealed class McpIntegrationTests
{
    private static readonly McpTarget Legacy = new(McpPeer.Catalog, McpTransport.StreamableHttp, McpRevision.Initialize);
    private static readonly McpTarget Modern = Legacy with { Revision = McpRevision.Discover };
    private static readonly JsonElement Sku = JsonSerializer.SerializeToElement(new { sku = "KIT-1042" });

    [Theory]
    [InlineData(McpTransport.Stdio, McpRevision.Initialize, false)]
    [InlineData(McpTransport.Stdio, McpRevision.Discover, false)]
    [InlineData(McpTransport.StreamableHttp, McpRevision.Initialize, true)]
    [InlineData(McpTransport.StreamableHttp, McpRevision.Discover, false)]
    public async Task PackagedPeerNegotiatesAndServesToolsResourcesAndPrompts(McpTransport transport, McpRevision revision, bool stateful)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(25));
        var target = new McpTarget(McpPeer.Catalog, transport, revision);
        await using var session = await LocalMcpSession.OpenAsync(target, McpAccess.ReadTool, deadline.Token);

        Assert.Equal(target.ProtocolVersion, session.Connection.NegotiatedVersion);
        Assert.Equal("1.0.0", session.Connection.ServerVersion);
        Assert.Equal("2.4.1", session.Connection.SdkVersion);
        Assert.Equal("aipatterns-catalog", session.Connection.Server);
        Assert.Equal(stateful, session.Connection.StatefulSession);
        Assert.True(session.Connection.Tools);
        Assert.True(session.Connection.Resources);
        Assert.True(session.Connection.Prompts);

        var tool = Assert.Single(await session.ListToolsAsync(deadline.Token));
        Assert.Equal("catalog/lookup_product", tool.QualifiedId);
        var resource = Assert.Single(await session.ListResourcesAsync(deadline.Token));
        Assert.Equal("inventory://catalog/stock-guide", resource.QualifiedId);
        Assert.Contains("catalog inventory", await session.ReadGuideAsync(deadline.Token), StringComparison.Ordinal);
        var prompt = Assert.Single(await session.ListPromptsAsync(deadline.Token));
        Assert.Equal("catalog/explain_stock", prompt.QualifiedId);
        Assert.Contains("held units", await session.ReadPromptAsync(deadline.Token), StringComparison.Ordinal);
        var result = await session.LookupAsync(tool.QualifiedId, Sku, deadline.Token);
        Assert.Equal("KIT-1042", result.GetProperty("sku").GetString());
        Assert.Equal(12, result.GetProperty("sellable").GetInt32());
    }

    [Fact]
    public async Task ASecondPeerDoesNotAdvertisePromptCapabilityOrShareTheToolNamespace()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(25));
        var reference = Modern with { Peer = McpPeer.Reference };
        var connections = await Task.WhenAll(LocalMcpSession.OpenAsync(Modern, McpAccess.ReadTool, deadline.Token),
            LocalMcpSession.OpenAsync(reference, McpAccess.ReadTool, deadline.Token));
        await using var first = connections[0];
        await using var second = connections[1];

        Assert.True(first.Connection.Prompts);
        Assert.False(second.Connection.Prompts);
        Assert.Equal("aipatterns-reference", second.Connection.Server);
        var promptError = await Assert.ThrowsAsync<LocalMcpException>(() => second.ListPromptsAsync(deadline.Token));
        Assert.Equal(RunProblemCode.McpCapabilityUnavailable, promptError.Code);
        var firstOffer = Assert.Single(await first.ListToolsAsync(deadline.Token));
        var secondOffer = Assert.Single(await second.ListToolsAsync(deadline.Token));
        Assert.Equal(firstOffer.Name, secondOffer.Name);
        Assert.NotEqual(firstOffer.QualifiedId, secondOffer.QualifiedId);
        var scopeError = await Assert.ThrowsAsync<LocalMcpException>(() => second.LookupAsync(firstOffer.QualifiedId, Sku, deadline.Token));
        Assert.Equal(RunProblemCode.McpAuthorizationFailed, scopeError.Code);
        Assert.Equal(12, (await second.LookupAsync(secondOffer.QualifiedId, Sku, deadline.Token)).GetProperty("sellable").GetInt32());
    }

    [Fact]
    public async Task DiscoveryDoesNotDowngradeToARestrictedInitializePeer()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        await using var host = await LocalMcpHttpHost.OpenAsync(McpPeer.Catalog, deadline.Token, supportedRevision: McpRevision.Initialize);

        var error = await Assert.ThrowsAsync<LocalMcpException>(() =>
            LocalMcpSession.ConnectHttpAsync(host, Modern, McpAccess.Browse, deadline.Token));

        Assert.Contains(error.Code, new[] { RunProblemCode.McpProtocolMismatch, RunProblemCode.McpUnavailable });
        await using var legacy = await LocalMcpSession.ConnectHttpAsync(host, Legacy, McpAccess.Browse, deadline.Token);
        Assert.Equal(McpTarget.InitializeVersion, legacy.Connection.NegotiatedVersion);
        Assert.Single(await legacy.ListToolsAsync(deadline.Token));
    }

    [Fact]
    public async Task TheClientChecksTheIdentityOfTheSelectedServer()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        await using var host = await LocalMcpHttpHost.OpenAsync(McpPeer.Reference, deadline.Token);

        var error = await Assert.ThrowsAsync<LocalMcpException>(() =>
            LocalMcpSession.ConnectHttpAsync(host, Modern, McpAccess.Browse, deadline.Token));

        Assert.Equal(RunProblemCode.McpProtocolMismatch, error.Code);
    }

    [Fact]
    public async Task LoopbackEndpointRequiresCredentialsAndRejectsForeignOriginAndHost()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        await using var host = await LocalMcpHttpHost.OpenAsync(McpPeer.Catalog, deadline.Token);
        using var http = NewHttp();
        using var missing = await http.GetAsync(host.Endpoint, deadline.Token);
        Assert.Equal(HttpStatusCode.Unauthorized, missing.StatusCode);

        using var invalid = new HttpRequestMessage(HttpMethod.Get, host.Endpoint);
        invalid.Headers.Authorization = new AuthenticationHeaderValue("Bearer", new string('0', 64));
        using var denied = await http.SendAsync(invalid, deadline.Token);
        Assert.Equal(HttpStatusCode.Unauthorized, denied.StatusCode);

        using var origin = new HttpRequestMessage(HttpMethod.Get, host.Endpoint);
        origin.Headers.Authorization = new AuthenticationHeaderValue("Bearer", host.Credential(McpAccess.Browse));
        origin.Headers.Add("Origin", "https://unrelated.example");
        using var originDenied = await http.SendAsync(origin, deadline.Token);
        Assert.Equal(HttpStatusCode.Forbidden, originDenied.StatusCode);

        using var target = new HttpRequestMessage(HttpMethod.Get, host.Endpoint);
        target.Headers.Authorization = new AuthenticationHeaderValue("Bearer", host.Credential(McpAccess.Browse));
        target.Headers.Host = "unrelated.example";
        using var hostDenied = await http.SendAsync(target, deadline.Token);
        Assert.Equal(HttpStatusCode.Forbidden, hostDenied.StatusCode);
        Assert.Equal(0, host.Reads);
    }

    [Fact]
    public async Task AStatefulSessionBelongsToTheAuthenticatedPrincipal()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        await using var host = await LocalMcpHttpHost.OpenAsync(McpPeer.Catalog, deadline.Token);
        using var clientHttp = NewHttp();
        await using var owner = await ConnectSdkAsync(host, clientHttp, McpAccess.ReadTool, McpTarget.InitializeVersion, deadline.Token);
        Assert.False(string.IsNullOrEmpty(owner.SessionId));

        using var client = NewHttp();
        using var crossPrincipal = new HttpRequestMessage(HttpMethod.Delete, host.Endpoint);
        crossPrincipal.Headers.Authorization = new AuthenticationHeaderValue("Bearer", host.Credential(McpAccess.Browse));
        crossPrincipal.Headers.Add("Mcp-Session-Id", owner.SessionId);
        crossPrincipal.Headers.Add("MCP-Protocol-Version", McpTarget.InitializeVersion);
        using var status = await client.SendAsync(crossPrincipal, deadline.Token);
        Assert.Equal(HttpStatusCode.Forbidden, status.StatusCode);
        Assert.Single((await owner.ListToolsAsync(new ListToolsRequestParams(), deadline.Token)).Tools);

        await using var second = await LocalMcpHttpHost.OpenAsync(McpPeer.Catalog, deadline.Token);
        using var otherPeer = new HttpRequestMessage(HttpMethod.Get, second.Endpoint);
        otherPeer.Headers.Authorization = new AuthenticationHeaderValue("Bearer", host.Credential(McpAccess.ReadTool));
        using var other = await client.SendAsync(otherPeer, deadline.Token);
        Assert.Equal(HttpStatusCode.Unauthorized, other.StatusCode);
    }

    [Theory]
    [InlineData(McpTarget.InitializeVersion)]
    [InlineData(McpTarget.DiscoverVersion)]
    public async Task ServerIndependentlyRejectsUnauthorizedAndInvalidRegisteredCalls(string version)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(25));
        await using var host = await LocalMcpHttpHost.OpenAsync(McpPeer.Catalog, deadline.Token);
        using var browseHttp = NewHttp();
        using var readHttp = NewHttp();
        await using var browser = await ConnectSdkAsync(host, browseHttp, McpAccess.Browse, version, deadline.Token);
        await using var reader = await ConnectSdkAsync(host, readHttp, McpAccess.ReadTool, version, deadline.Token);

        Assert.Single((await browser.ListToolsAsync(new ListToolsRequestParams(), deadline.Token)).Tools);
        var unauthorized = await Assert.ThrowsAsync<McpProtocolException>(() =>
            browser.CallToolAsync(Lookup("KIT-1042"), deadline.Token).AsTask());
        Assert.Equal(LocalMcpErrors.ScopeDenied, unauthorized.ErrorCode);
        var malformed = await Assert.ThrowsAsync<McpProtocolException>(() =>
            reader.CallToolAsync(Lookup(1042), deadline.Token).AsTask());
        Assert.Equal(McpErrorCode.InvalidParams, malformed.ErrorCode);
        var outOfScope = await Assert.ThrowsAsync<McpProtocolException>(() =>
            reader.CallToolAsync(Lookup("KIT-2084"), deadline.Token).AsTask());
        Assert.Equal(LocalMcpErrors.ScopeDenied, outOfScope.ErrorCode);
        Assert.Equal(0, host.Reads);

        var result = await reader.CallToolAsync(Lookup("KIT-1042"), deadline.Token);

        Assert.False(result.IsError ?? false);
        Assert.Equal(12, result.StructuredContent!.Value.GetProperty("sellable").GetInt32());
        Assert.Equal(1, host.Reads);
    }

    [Theory]
    [InlineData(McpRevision.Initialize)]
    [InlineData(McpRevision.Discover)]
    public async Task CallerCancellationInterruptsAnActiveSdkServerOperation(McpRevision revision)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        await using var host = await LocalMcpHttpHost.OpenAsync(McpPeer.Catalog, deadline.Token, lookupDelay: TimeSpan.FromSeconds(4));
        await using var session = await LocalMcpSession.ConnectHttpAsync(host, Legacy with { Revision = revision }, McpAccess.ReadTool, deadline.Token);
        using var caller = CancellationTokenSource.CreateLinkedTokenSource(deadline.Token);

        var pending = session.LookupAsync("catalog/lookup_product", Sku, caller.Token);
        await WaitForAsync(() => host.ActiveReads == 1, deadline.Token);
        caller.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending);
        await WaitForAsync(() => host.CancelledReads == 1 && host.ActiveReads == 0, deadline.Token);
        Assert.Equal(1, host.Reads);
    }

    [Theory]
    [InlineData(McpRevision.Initialize)]
    [InlineData(McpRevision.Discover)]
    public async Task RequestDeadlineTimesOutABlockedReadWithoutRetrying(McpRevision revision)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        await using var host = await LocalMcpHttpHost.OpenAsync(McpPeer.Catalog, deadline.Token, lookupDelay: TimeSpan.FromSeconds(4));
        await using var session = await LocalMcpSession.ConnectHttpAsync(host, Modern with { Revision = revision }, McpAccess.ReadTool, deadline.Token,
            requestTimeout: TimeSpan.FromSeconds(1));

        var error = await Assert.ThrowsAsync<LocalMcpException>(() => session.LookupAsync("catalog/lookup_product", Sku, deadline.Token));

        Assert.Equal(RunProblemCode.Timeout, error.Code);
        await WaitForAsync(() => host.CancelledReads == 1 && host.ActiveReads == 0, deadline.Token);
        Assert.Equal(1, host.Reads);
    }

    [Fact]
    public async Task AClosedServerProducesABoundedConnectionError()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        await using var host = await LocalMcpHttpHost.OpenAsync(McpPeer.Catalog, deadline.Token);
        await using var session = await LocalMcpSession.ConnectHttpAsync(host, Modern, McpAccess.Browse, deadline.Token);
        Assert.Single(await session.ListToolsAsync(deadline.Token));

        await host.DisposeAsync();
        var error = await Assert.ThrowsAsync<LocalMcpException>(() => session.ListToolsAsync(deadline.Token));

        Assert.Equal(RunProblemCode.McpUnavailable, error.Code);
    }

    private static HttpClient NewHttp() => new(new SocketsHttpHandler { UseProxy = false, AllowAutoRedirect = false, UseCookies = false });

    private static async Task<McpClient> ConnectSdkAsync(LocalMcpHttpHost host, HttpClient http, McpAccess access, string version,
        CancellationToken cancellationToken)
    {
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", host.Credential(access));
        var transport = new HttpClientTransport(new HttpClientTransportOptions
        {
            Endpoint = host.Endpoint,
            TransportMode = HttpTransportMode.StreamableHttp,
            EnableStandaloneGetStream = false
        }, http, ownsHttpClient: false);
        return await McpClient.CreateAsync(transport, new McpClientOptions { ProtocolVersion = version }, cancellationToken: cancellationToken);
    }

    private static CallToolRequestParams Lookup<T>(T value) => new()
    {
        Name = "lookup_product",
        Arguments = new Dictionary<string, JsonElement>(StringComparer.Ordinal)
        {
            ["sku"] = JsonSerializer.SerializeToElement(value)
        }
    };

    private static async Task WaitForAsync(Func<bool> condition, CancellationToken token)
    {
        while (!condition())
        {
            await Task.Delay(TimeSpan.FromMilliseconds(10), token);
        }
    }
}
