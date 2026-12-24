namespace AIEngineeringPatterns.Providers.ChatCompletions;

internal sealed class OpenAiCompatibleProvider(HttpClient client, Uri endpoint, string model, string? credential)
    : ChatCompletionsProvider(model, official: false)
{
    protected override Task<ProviderBody> OpenAsync(byte[] payload, CancellationToken cancellationToken)
    {
        return ProviderHttp.PostAsync(client, new Uri(endpoint, "chat/completions"), payload, credential, cancellationToken);
    }
}
