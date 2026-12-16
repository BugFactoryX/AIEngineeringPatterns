namespace AIEngineeringPatterns.Mcp.Server;

internal sealed class LocalTokens
{
    private readonly byte[] _browseHash;
    private readonly byte[] _readHash;

    internal LocalTokens(string browse, string read)
    {
        if (!IsToken(browse) || !IsToken(read) || string.Equals(browse, read, StringComparison.Ordinal))
        {
            throw new ArgumentException("Supply two distinct 64-character hexadecimal MCP access tokens.");
        }

        Browse = browse;
        Read = read;
        _browseHash = Hash(browse);
        _readHash = Hash(read);
    }

    internal string Browse { get; }

    internal string Read { get; }

    internal static LocalTokens Generate() =>
        new(Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32)), Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32)));

    internal McpAccess Authenticate(string presented)
    {
        if (!IsToken(presented))
        {
            return McpAccess.None;
        }

        var hash = Hash(presented);
        var browse = CryptographicOperations.FixedTimeEquals(hash, _browseHash);
        var read = CryptographicOperations.FixedTimeEquals(hash, _readHash);
        return read ? McpAccess.ReadTool : browse ? McpAccess.Browse : McpAccess.None;
    }

    private static bool IsToken(string value) => value.Length == 64 && value.All(Uri.IsHexDigit);

    private static byte[] Hash(string value) => SHA256.HashData(Encoding.ASCII.GetBytes(value));
}

internal sealed class LocalBearerAuthentication(
    IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder, LocalTokens tokens, LocalPeerIdentity identity)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    internal const string SchemeName = "LocalMcp";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        const string prefix = "Bearer ";
        var header = Request.Headers.Authorization;
        if (header.Count != 1 || header[0] is not { } value || !value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var access = tokens.Authenticate(value[prefix.Length..]);
        if (access == McpAccess.None)
        {
            return Task.FromResult(AuthenticateResult.Fail("Invalid local MCP credential."));
        }

        var scope = access == McpAccess.ReadTool ? "read" : "browse";
        var claims = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, $"{identity.Name}:{scope}")], SchemeName);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(claims), SchemeName)));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.Headers.WWWAuthenticate = "Bearer";
        return Task.CompletedTask;
    }
}

internal sealed record LocalPeerIdentity(string Name);
