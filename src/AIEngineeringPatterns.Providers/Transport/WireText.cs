namespace AIEngineeringPatterns.Providers.Transport;

internal static class WireText
{
    private const int ReadBufferSize = 4096;
    private const int MaxResponseCharacters = 1_048_576;

    public static JsonSerializerOptions JsonOptions { get; } = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        AllowDuplicateProperties = false
    };

    public static T Parse<T>(string text) where T : class
    {
        try
        {
            return JsonSerializer.Deserialize<T>(text, JsonOptions) ?? throw InvalidResponse();
        }
        catch (JsonException)
        {
            throw InvalidResponse();
        }
    }

    public static async Task<string> ReadAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var reader = CreateReader(stream);
        var text = new StringBuilder();
        var buffer = new char[ReadBufferSize];
        while (true)
        {
            int read = await ReadChunkAsync(reader, buffer, cancellationToken);
            if (read == 0)
            {
                return text.ToString();
            }

            EnforceLimit(text.Length + read);
            text.Append(buffer, 0, read);
        }
    }

    public static async IAsyncEnumerable<string> LinesAsync(Stream stream, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        using var reader = CreateReader(stream);
        var line = new StringBuilder();
        var buffer = new char[ReadBufferSize];
        var total = 0;
        var skipLineFeed = false;
        while (true)
        {
            int read = await ReadChunkAsync(reader, buffer, cancellationToken);
            if (read == 0)
            {
                break;
            }

            total += read;
            EnforceLimit(total);
            for (var index = 0; index < read; index++)
            {
                var character = buffer[index];
                if (skipLineFeed)
                {
                    skipLineFeed = false;
                    if (character == '\n')
                    {
                        continue;
                    }
                }

                if (character is '\r' or '\n')
                {
                    skipLineFeed = character == '\r';
                    yield return line.ToString();
                    line.Clear();
                }
                else
                {
                    line.Append(character);
                }
            }
        }

        if (line.Length > 0)
        {
            yield return line.ToString();
        }
    }

    public static TokenUsage Usage(int? input, int? output)
    {
        if (input < 0 || output < 0)
        {
            throw InvalidResponse();
        }

        return input is null && output is null ? TokenUsage.Unknown : new TokenUsage(input, output, UsageSource.Reported);
    }

    public static string? ModelId(string? model) => model is { Length: > 0 and <= 200 } &&
        model.All(character => char.IsAsciiLetterOrDigit(character) || character is '.' or '_' or '-' or '/' or ':' or '@' or '+')
        ? model
        : null;

    public static ChatProviderException InvalidResponse() =>
        new(RunProblemCode.InvalidResponse, "The provider returned an invalid response for the text chat contract.");

    public static ChatProviderException UnexpectedTool() =>
        new(RunProblemCode.UnexpectedToolCall, "The provider returned a tool proposal outside an admitted tool turn.");

    public static ChatProviderException InvalidTool() =>
        new(RunProblemCode.InvalidToolCall, "The provider returned a malformed tool proposal.");

    private static StreamReader CreateReader(Stream stream) =>
        new(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true), leaveOpen: true);

    private static async ValueTask<int> ReadChunkAsync(StreamReader reader, char[] buffer, CancellationToken cancellationToken)
    {
        try
        {
            return await reader.ReadAsync(buffer.AsMemory(), cancellationToken);
        }
        catch (IOException)
        {
            throw ProviderHttp.TransportError();
        }
        catch (DecoderFallbackException)
        {
            throw InvalidResponse();
        }
    }

    private static void EnforceLimit(int length)
    {
        if (length > MaxResponseCharacters)
        {
            throw new ChatProviderException(RunProblemCode.ResponseLimitExceeded, "The provider response exceeded the transport character limit.");
        }
    }
}
