namespace AIEngineeringPatterns.Mcp.Server;

public sealed class LocalMcpHttpHost : IAsyncDisposable
{
    private readonly WebApplication _app;
    private readonly LocalTokens _tokens;
    private readonly LocalMcpContent _content;
    private int _disposed;

    private LocalMcpHttpHost(WebApplication app, LocalTokens tokens, LocalMcpContent content)
    {
        _app = app;
        _tokens = tokens;
        _content = content;
        if (app.Urls.Count != 1 || !Uri.TryCreate(app.Urls.Single(), UriKind.Absolute, out var address) ||
            address.Scheme != Uri.UriSchemeHttp || !string.Equals(address.Host, "127.0.0.1", StringComparison.Ordinal) || address.Port < 1)
        {
            throw new InvalidOperationException("The local MCP server must own exactly one IPv4 loopback endpoint.");
        }

        Endpoint = new Uri(address, "/mcp");
    }

    public Uri Endpoint { get; }

    public int Reads => _content.Reads;

    public int ActiveReads => _content.ActiveReads;

    public int CancelledReads => _content.CancelledReads;

    public string Credential(McpAccess access) => access switch
    {
        McpAccess.Browse => _tokens.Browse,
        McpAccess.ReadTool => _tokens.Read,
        _ => throw new ArgumentException("Choose a local MCP role.", nameof(access))
    };

    public static Task<LocalMcpHttpHost> OpenAsync(McpPeer peer, CancellationToken cancellationToken, TimeSpan lookupDelay = default,
        McpRevision? supportedRevision = null) =>
        StartAsync(peer, LocalTokens.Generate(), 0, lookupDelay, cancellationToken, supportedRevision);

    internal static async Task<LocalMcpHttpHost> StartAsync(McpPeer peer, LocalTokens tokens, int port, TimeSpan lookupDelay,
        CancellationToken cancellationToken, McpRevision? supportedRevision = null)
    {
        if (!Enum.IsDefined(peer) || (supportedRevision is { } revision && !Enum.IsDefined(revision)) ||
            port is < 0 or > 65_535 || lookupDelay < TimeSpan.Zero || lookupDelay > TimeSpan.FromSeconds(5))
        {
            throw new ArgumentException("Choose a known peer and bounded local HTTP settings.");
        }

        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { Args = [], ContentRootPath = AppContext.BaseDirectory });
        builder.Configuration.Sources.Clear();
        builder.Configuration.AddInMemoryCollection();
        builder.Logging.ClearProviders();
        builder.WebHost.PreferHostingUrls(false);
        builder.WebHost.ConfigureKestrel(options =>
        {
            options.Configure(new ConfigurationBuilder().Build(), reloadOnChange: false);
            options.Listen(IPAddress.Loopback, port);
            options.Limits.MaxRequestBodySize = 16_384;
            options.Limits.MaxConcurrentConnections = 16;
        });
        builder.Services.AddSingleton(tokens);
        builder.Services.AddSingleton(new LocalPeerIdentity(peer == McpPeer.Catalog ? "catalog" : "reference"));
        builder.Services.AddAuthentication(LocalBearerAuthentication.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, LocalBearerAuthentication>(LocalBearerAuthentication.SchemeName, null);
        builder.Services.AddAuthorization();

        var content = new LocalMcpContent(peer, McpAccess.None, lookupDelay, supportedRevision);
        content.Register(builder.Services).WithHttpTransport(options =>
        {
            options.SessionMode = HttpServerSessionMode.StatefulForInitializeClients;
            // Bound the legacy sessions intentionally kept for the 2025-11-25 compatibility profile.
#pragma warning disable MCP9006
            options.IdleTimeout = TimeSpan.FromSeconds(60);
            options.MaxIdleSessionCount = 8;
#pragma warning restore MCP9006
        });

        var app = builder.Build();
        app.Use(ValidateLoopbackAsync);
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapMcp("/mcp").RequireAuthorization();
        try
        {
            await app.StartAsync(cancellationToken);
            return new LocalMcpHttpHost(app, tokens, content);
        }
        catch
        {
            await app.DisposeAsync();
            throw;
        }
    }

    public Task WaitForShutdownAsync(CancellationToken cancellationToken) => _app.WaitForShutdownAsync(cancellationToken);

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(3));
        try
        {
            await _app.StopAsync(timeout.Token);
        }
        finally
        {
            await _app.DisposeAsync();
        }
    }

    private static Task ValidateLoopbackAsync(HttpContext context, RequestDelegate next)
    {
        var request = context.Request;
        var origin = request.Headers.Origin;
        if (!string.Equals(request.Host.Host, "127.0.0.1", StringComparison.Ordinal) ||
            (request.Host.Port ?? 80) != context.Connection.LocalPort ||
            context.Connection.RemoteIpAddress is not { } address || !IPAddress.IsLoopback(address) ||
            (origin.Count != 0 && (origin.Count != 1 ||
                !string.Equals(origin[0], $"http://{request.Host.Value}", StringComparison.Ordinal))))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }

        return next(context);
    }
}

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
