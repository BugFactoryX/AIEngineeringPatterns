namespace AIEngineeringPatterns.Providers.Ollama;

internal sealed class OllamaProvider(HttpClient client, Uri endpoint, string model, string? credential) : IChatProvider
{
    public async Task<ChatResponse> CompleteAsync(ChatRequest request, CancellationToken cancellationToken)
    {
        using var body = await OpenAsync(request, stream: false, cancellationToken);
        var frame = Parse(await WireText.ReadAsync(body.Stream, cancellationToken));
        if (frame.Done != true)
        {
            throw WireText.InvalidResponse();
        }

        var terminal = Termination(frame);
        IReadOnlyList<ToolCall>? calls = null;
        if (frame.Message.ToolCalls is { Length: > 0 } proposals)
        {
            if (request.Tools is null)
            {
                throw WireText.UnexpectedTool();
            }

            if (terminal.Reason == ChatStopReason.Completed)
            {
                calls = proposals.Select((proposal, index) => ReadToolCall(proposal, request.Messages.Count, index)).ToArray();
                terminal = terminal with { Reason = ChatStopReason.ToolCalls };
            }
        }

        return new ChatResponse(frame.Message.Content ?? string.Empty, terminal, calls);
    }

    public async IAsyncEnumerable<ChatUpdate> StreamAsync(ChatRequest request, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        using var body = await OpenAsync(request, stream: true, cancellationToken);
        await foreach (var line in WireText.LinesAsync(body.Stream, cancellationToken))
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var frame = Parse(line);
            if (frame.Message.ToolCalls is { Length: > 0 })
            {
                throw WireText.UnexpectedTool();
            }

            if (!string.IsNullOrEmpty(frame.Message.Content))
            {
                yield return new ChatUpdate.Text(frame.Message.Content);
            }

            if (frame.Done == true)
            {
                yield return new ChatUpdate.Completed(Termination(frame));
                yield break;
            }
        }

        throw new ChatProviderException(RunProblemCode.IncompleteStream, "The Ollama stream ended without a done frame.");
    }

    private Task<ProviderBody> OpenAsync(ChatRequest request, bool stream, CancellationToken cancellationToken)
    {
        if (stream && request.Tools is not null)
        {
            throw new ChatProviderException(RunProblemCode.UnsupportedCapability, "Tool calling requires buffered chat.");
        }

        var messages = request.Messages.Select(message => new WireMessage(message.Role switch
        {
            MessageRole.System => "system",
            MessageRole.User => "user",
            MessageRole.Assistant => "assistant",
            MessageRole.Tool => "tool",
            _ => throw new ChatProviderException(RunProblemCode.InvalidConfiguration, "A message uses an unsupported role.")
        }, message.Text, message.ToolCalls?.Select(call =>
            new WireToolCall(call.HasProviderId ? call.Id : null, new WireFunctionCall(call.Name, ParseArguments(call.Arguments)))).ToArray(),
            message.ToolName, message.ToolCallId)).ToArray();
        JsonElement? format = request.OutputFormat switch
        {
            ChatOutputFormat.JsonObject => JsonSerializer.SerializeToElement("json"),
            ChatOutputFormat.JsonSchema schema => schema.Schema,
            _ => null
        };
        var tools = request.Tools?.Functions.Select(function =>
            new WireToolDefinition("function", new WireFunctionDefinition(function.Name, function.Description, function.InputSchema))).ToArray();
        var payload = new RequestBody(model, messages, stream, new PredictionOptions(request.MaxOutputTokens), format, tools);
        return ProviderHttp.PostAsync(client, new Uri(endpoint, "api/chat"),
            JsonSerializer.SerializeToUtf8Bytes(payload, WireText.JsonOptions), credential, cancellationToken);
    }

    private static Frame Parse(string text)
    {
        var frame = WireText.Parse<Frame>(text);
        if (!string.IsNullOrEmpty(frame.Error))
        {
            throw new ChatProviderException(RunProblemCode.ProviderRejected, "The Ollama endpoint returned an error frame.");
        }

        if (frame.Done is null || frame.Message is null || frame.Message.Role is not (null or "assistant") ||
            (frame.Message.Content is null && frame.Message.ToolCalls is not { Length: > 0 }))
        {
            throw WireText.InvalidResponse();
        }

        return frame;
    }

    private static ToolCall ReadToolCall(WireToolCall? proposal, int messageCount, int index)
    {
        if (proposal?.Function is not { Name: { } name, Arguments.ValueKind: JsonValueKind.Object } function)
        {
            throw WireText.InvalidTool();
        }

        // Older responses correlate by tool name and order. Generate a host-only ID for evidence in that case.
        var hasProviderId = !string.IsNullOrEmpty(proposal.Id);
        var id = hasProviderId ? proposal.Id! : FormattableString.Invariant($"ollama-{messageCount}-{index}");
        var call = new ToolCall(id, name, function.Arguments.GetRawText(), hasProviderId);
        return call.HasValidIdentity() ? call : throw WireText.InvalidTool();
    }

    private static JsonElement ParseArguments(string arguments)
    {
        try
        {
            var value = JsonSerializer.Deserialize<JsonElement>(arguments);
            return value.ValueKind == JsonValueKind.Object ? value : throw WireText.InvalidTool();
        }
        catch (JsonException)
        {
            throw WireText.InvalidTool();
        }
    }

    private static ChatTermination Termination(Frame frame)
    {
        var reason = frame.DoneReason switch
        {
            "length" => ChatStopReason.Truncated,
            "stop" or null => ChatStopReason.Completed,
            _ => throw WireText.InvalidResponse()
        };
        return new ChatTermination(reason, WireText.Usage(frame.PromptEvalCount, frame.EvalCount), WireText.ModelId(frame.Model));
    }

    private sealed record RequestBody(string Model, WireMessage[] Messages, bool Stream, PredictionOptions Options, JsonElement? Format,
        WireToolDefinition[]? Tools);
    private sealed record PredictionOptions(int NumPredict);
    private sealed record WireMessage(string? Role, string? Content, WireToolCall?[]? ToolCalls = null, string? ToolName = null,
        string? ToolCallId = null);
    private sealed record WireToolCall(string? Id, WireFunctionCall? Function);
    private sealed record WireFunctionCall(string? Name, JsonElement Arguments);
    private sealed record WireToolDefinition(string Type, WireFunctionDefinition Function);
    private sealed record WireFunctionDefinition(string Name, string Description, JsonElement Parameters);
    private sealed record Frame(string? Model, WireMessage Message, bool? Done, string? DoneReason,
        int? PromptEvalCount, int? EvalCount, string? Error);
}
