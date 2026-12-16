namespace AIEngineeringPatterns.Providers.Transport;

internal static class ProviderHttp
{
    public static async Task<ProviderBody> PostAsync(HttpClient client, Uri target, byte[] payload, string? credential,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, target);
        request.Content = new ByteArrayContent(payload);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        if (credential is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", credential);
        }

        HttpResponseMessage? response = null;
        try
        {
            response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                throw StatusError((int)response.StatusCode);
            }

            var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            var body = new ProviderBody(stream, response);
            response = null;
            return body;
        }
        catch (Exception error) when (error is HttpRequestException or IOException)
        {
            throw TransportError();
        }
        finally
        {
            response?.Dispose();
        }
    }

    public static ChatProviderException StatusError(int status)
    {
        return status switch
        {
            401 or 403 => new ChatProviderException(RunProblemCode.AuthenticationFailed, $"The selected endpoint denied authentication (HTTP {status})."),
            429 => new ChatProviderException(RunProblemCode.RateLimited, "The selected endpoint is rate limited (HTTP 429)."),
            >= 500 or <= 0 => new ChatProviderException(RunProblemCode.ProviderUnavailable, "The selected endpoint is temporarily unavailable."),
            _ => new ChatProviderException(RunProblemCode.ProviderRejected, $"The selected endpoint rejected the request (HTTP {status}).")
        };
    }

    public static ChatProviderException TransportError() =>
        new(RunProblemCode.ProviderUnavailable, "The connection to the selected endpoint failed.");
}

internal sealed class ProviderBody(Stream stream, IDisposable response) : IDisposable
{
    public Stream Stream { get; } = stream;

    public void Dispose() => response.Dispose();
}
