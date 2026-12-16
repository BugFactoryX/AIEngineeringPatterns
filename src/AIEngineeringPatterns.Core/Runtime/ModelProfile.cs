namespace AIEngineeringPatterns.Core.Runtime;

public enum ProviderKind
{
    Mock,
    OpenAI,
    Ollama,
    OpenAICompatible
}

public enum CapabilityStatus
{
    Unknown,
    Supported,
    Unsupported
}

public enum CapabilitySource
{
    SimulatedFixture,
    OperatorProfile
}

public enum LiveChatProfile
{
    Text,
    Streaming,
    Json,
    Structured,
    Tools
}

public sealed record ModelCapabilities(
    CapabilityStatus Text,
    CapabilityStatus Streaming,
    CapabilityStatus TokenUsage,
    CapabilitySource Source,
    CapabilityStatus JsonOutput = CapabilityStatus.Unknown,
    CapabilityStatus StructuredOutput = CapabilityStatus.Unknown,
    CapabilityStatus ToolCalling = CapabilityStatus.Unknown);

public sealed class ModelProfile
{
    public const string StreamingFixture = "fixture-stream";
    public const string TextFixture = "fixture-text";

    private const int MaxModelIdLength = 200;
    private static readonly Uri OpenAIEndpoint = new("https://api.openai.com/v1/");
    private static readonly Uri OllamaEndpoint = new("http://127.0.0.1:11434/");

    private ModelProfile(ProviderKind provider, string model, Uri? endpoint, ModelCapabilities capabilities, int? contextWindowTokens)
    {
        Provider = provider;
        Model = model;
        Endpoint = endpoint;
        Capabilities = capabilities;
        ContextWindowTokens = contextWindowTokens;
    }

    public ProviderKind Provider { get; }

    public string Model { get; }

    public Uri? Endpoint { get; }

    public ModelCapabilities Capabilities { get; }

    public int? ContextWindowTokens { get; }

    public static ModelProfile Offline(string model = StreamingFixture)
    {
        var streaming = model switch
        {
            StreamingFixture => CapabilityStatus.Supported,
            TextFixture => CapabilityStatus.Unsupported,
            _ => throw new ArgumentException("Choose the fixture-stream or fixture-text model for offline execution.", nameof(model))
        };

        return new ModelProfile(ProviderKind.Mock, model, null,
            new ModelCapabilities(CapabilityStatus.Supported, streaming, CapabilityStatus.Supported, CapabilitySource.SimulatedFixture,
                CapabilityStatus.Supported, CapabilityStatus.Supported, CapabilityStatus.Supported), 4096);
    }

    public static ModelProfile Live(ProviderKind provider, string model, LiveChatProfile profile, string? endpoint = null,
        int? contextWindowTokens = null)
    {
        if (string.IsNullOrWhiteSpace(model) || model.Length > MaxModelIdLength ||
            model.Any(character => !char.IsAsciiLetterOrDigit(character) && character is not ('.' or '_' or '-' or '/' or ':' or '@' or '+')))
        {
            throw new ArgumentException("Provide a model ID using letters, digits, or the supported model ID separators.", nameof(model));
        }

        if (contextWindowTokens is <= 0)
        {
            throw new ArgumentException("The declared context window must be positive.", nameof(contextWindowTokens));
        }

        if (!Enum.IsDefined(profile))
        {
            throw new ArgumentException("Select the text, streaming, json, structured, or tools capability profile.", nameof(profile));
        }

        Uri target = provider switch
        {
            ProviderKind.OpenAI when endpoint is null => OpenAIEndpoint,
            ProviderKind.OpenAI => throw new ArgumentException("The OpenAI provider uses its fixed official endpoint.", nameof(endpoint)),
            ProviderKind.Ollama when endpoint is null => OllamaEndpoint,
            ProviderKind.Ollama or ProviderKind.OpenAICompatible => ParseEndpoint(endpoint),
            _ => throw new ArgumentException("Select a live provider.", nameof(provider))
        };

        var streaming = profile == LiveChatProfile.Streaming ? CapabilityStatus.Supported : CapabilityStatus.Unknown;
        var json = profile is LiveChatProfile.Json or LiveChatProfile.Structured ? CapabilityStatus.Supported : CapabilityStatus.Unknown;
        var structured = profile == LiveChatProfile.Structured ? CapabilityStatus.Supported : CapabilityStatus.Unknown;
        var tools = profile == LiveChatProfile.Tools ? CapabilityStatus.Supported : CapabilityStatus.Unknown;
        return new ModelProfile(provider, model, target,
            new ModelCapabilities(CapabilityStatus.Supported, streaming, CapabilityStatus.Unknown, CapabilitySource.OperatorProfile,
                json, structured, tools), contextWindowTokens);
    }

    private static Uri ParseEndpoint(string? endpoint)
    {
        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var address) ||
            address.Host.Length == 0 || !string.IsNullOrEmpty(address.UserInfo) ||
            !string.IsNullOrEmpty(address.Query) || !string.IsNullOrEmpty(address.Fragment) ||
            (address.Scheme != Uri.UriSchemeHttps && (address.Scheme != Uri.UriSchemeHttp || !address.IsLoopback)))
        {
            throw new ArgumentException("Provide an HTTPS endpoint or loopback HTTP endpoint without credentials, query, or fragment.", nameof(endpoint));
        }

        return new UriBuilder(address) { Path = address.AbsolutePath.TrimEnd('/') + "/" }.Uri;
    }
}
