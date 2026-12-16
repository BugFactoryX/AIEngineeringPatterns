namespace AIEngineeringPatterns.Providers;

public sealed class LiveProviderFactory : IDisposable
{
    private readonly Lazy<HttpClient> _remoteClient = new(() => CreateHttpClient(loopback: false));
    private readonly Lazy<HttpClient> _loopbackClient = new(() => CreateHttpClient(loopback: true));
    private readonly Func<string, string?> _readSecret;
    private readonly HttpClient? _injectedClient;

    public LiveProviderFactory(Func<string, string?> readSecret, HttpClient? client = null)
    {
        _readSecret = readSecret;
        _injectedClient = client;
    }

    public IChatProvider Create(ModelProfile profile)
    {
        var endpoint = profile.Endpoint ??
            throw new ChatProviderException(RunProblemCode.InvalidConfiguration, "A live provider must declare an endpoint.");
        return profile.Provider switch
        {
            ProviderKind.OpenAI => CreateOpenAI(profile.Model, endpoint),
            ProviderKind.Ollama => new OllamaProvider(ClientFor(endpoint), endpoint, profile.Model, ReadSecret("AIPATTERNS_OLLAMA_API_KEY")),
            ProviderKind.OpenAICompatible => new OpenAiCompatibleProvider(
                ClientFor(endpoint), endpoint, profile.Model, ReadSecret("AIPATTERNS_COMPATIBLE_API_KEY")),
            _ => throw new ChatProviderException(RunProblemCode.InvalidConfiguration, "The selected provider is not a live adapter.")
        };
    }

    public void Dispose()
    {
        if (_loopbackClient.IsValueCreated)
        {
            _loopbackClient.Value.Dispose();
        }

        if (_remoteClient.IsValueCreated)
        {
            _remoteClient.Value.Dispose();
        }
    }

    internal static HttpClientHandler CreateHandler(bool loopback) => new()
    {
        AllowAutoRedirect = false,
        UseCookies = false,
        UseProxy = !loopback
    };

    private HttpClient ClientFor(Uri endpoint) => _injectedClient ?? (endpoint.IsLoopback ? _loopbackClient.Value : _remoteClient.Value);

    private OpenAiProvider CreateOpenAI(string model, Uri endpoint)
    {
        var secret = ReadSecret("OPENAI_API_KEY") ??
            throw new ChatProviderException(RunProblemCode.MissingCredential, "Set OPENAI_API_KEY for the official OpenAI provider.");
        var options = new OpenAIClientOptions
        {
            Endpoint = endpoint,
            RetryPolicy = new ClientRetryPolicy(0),
            NetworkTimeout = TimeSpan.FromSeconds(RunLimits.MaximumTimeoutSeconds),
            Transport = new HttpClientPipelineTransport(ClientFor(endpoint))
        };
        return new OpenAiProvider(new ChatClient(model, new ApiKeyCredential(secret), options), model);
    }

    private string? ReadSecret(string variable)
    {
        var secret = _readSecret(variable)?.Trim();
        if (string.IsNullOrEmpty(secret))
        {
            return null;
        }

        if (secret.Any(character => character < '!' || character > '~'))
        {
            throw new ChatProviderException(RunProblemCode.InvalidConfiguration, "The selected endpoint credential has an invalid format.");
        }

        return secret;
    }

    private static HttpClient CreateHttpClient(bool loopback)
    {
        return new HttpClient(CreateHandler(loopback))
        {
            Timeout = Timeout.InfiniteTimeSpan
        };
    }
}
