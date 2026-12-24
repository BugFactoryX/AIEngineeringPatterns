namespace AIEngineeringPatterns.Providers.ChatCompletions;

internal sealed class OpenAiProvider(ChatClient client, string model) : ChatCompletionsProvider(model, official: true)
{
    protected override async Task<ProviderBody> OpenAsync(byte[] payload, CancellationToken cancellationToken)
    {
        using var content = BinaryContent.Create(BinaryData.FromBytes(payload));
        var options = new RequestOptions
        {
            BufferResponse = false,
            CancellationToken = cancellationToken,
            ErrorOptions = ClientErrorBehaviors.NoThrow
        };
        try
        {
            var result = await client.CompleteChatAsync(content, options);
            var response = result.GetRawResponse();
            if (response.Status is < 200 or >= 300)
            {
                var status = response.Status;
                response.Dispose();
                throw ProviderHttp.StatusError(status);
            }

            if (response.ContentStream is null)
            {
                response.Dispose();
                throw WireText.InvalidResponse();
            }

            return new ProviderBody(response.ContentStream, response);
        }
        catch (ClientResultException error)
        {
            var status = error.Status;
            error.GetRawResponse()?.Dispose();
            throw ProviderHttp.StatusError(status);
        }
        catch (Exception error) when (error is HttpRequestException or IOException)
        {
            throw ProviderHttp.TransportError();
        }
    }
}
