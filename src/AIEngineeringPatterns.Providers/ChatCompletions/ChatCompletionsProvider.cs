namespace AIEngineeringPatterns.Providers.ChatCompletions;

internal abstract class ChatCompletionsProvider(string model, bool official) : IChatProvider
{
    private const string DoneMarker = "[DONE]";

    public async Task<ChatResponse> CompleteAsync(ChatRequest request, CancellationToken cancellationToken)
    {
        using var body = await OpenAsync(Serialize(request, stream: false), cancellationToken);
        var frame = WireText.Parse<Frame>(await WireText.ReadAsync(body.Stream, cancellationToken));
        if (frame.Choices is not [var choice] || choice?.Message is null)
        {
            throw WireText.InvalidResponse();
        }

        var message = choice.Message;
        if (message.Role is not (null or "assistant"))
        {
            throw WireText.InvalidResponse();
        }

        var hasCalls = message.ToolCalls is { Length: > 0 };
        if (message.FunctionCall is { ValueKind: not (JsonValueKind.Null or JsonValueKind.Undefined) } ||
            (request.Tools is null && (hasCalls || choice.FinishReason == "tool_calls")))
        {
            throw WireText.UnexpectedTool();
        }

        var reason = StopReason(choice.FinishReason, !string.IsNullOrEmpty(message.Refusal), request.Tools is not null);
        IReadOnlyList<ToolCall>? calls = null;
        if (reason == ChatStopReason.ToolCalls)
        {
            if (message.ToolCalls is not { Length: > 0 } tools)
            {
                throw WireText.InvalidTool();
            }

            calls = tools.Select(ReadToolCall).ToArray();
        }
        else if (hasCalls && reason == ChatStopReason.Completed)
        {
            throw WireText.InvalidTool();
        }

        var usage = frame.Usage is { } known ? WireText.Usage(known.PromptTokens, known.CompletionTokens) : TokenUsage.Unknown;
        return new ChatResponse(message.Content ?? string.Empty, new ChatTermination(reason, usage, WireText.ModelId(frame.Model)), calls);
    }

    public async IAsyncEnumerable<ChatUpdate> StreamAsync(ChatRequest request, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        using var body = await OpenAsync(Serialize(request, stream: true), cancellationToken);
        var usage = TokenUsage.Unknown;
        ChatStopReason? reason = null;
        string? reportedModel = null;
        var refusal = false;
        var eventData = new StringBuilder();

        await foreach (var line in WireText.LinesAsync(body.Stream, cancellationToken))
        {
            if (line.StartsWith("data:", StringComparison.Ordinal))
            {
                if (eventData.Length > 0)
                {
                    eventData.Append('\n');
                }

                eventData.Append(line.AsSpan(5).TrimStart(' '));
                continue;
            }

            if (line.Length != 0 || eventData.Length == 0)
            {
                continue;
            }

            var data = eventData.ToString();
            eventData.Clear();
            if (data == DoneMarker)
            {
                if (reason is null)
                {
                    throw IncompleteStream();
                }

                yield return new ChatUpdate.Completed(new ChatTermination(reason.Value, usage, reportedModel));
                yield break;
            }

            var frame = WireText.Parse<Frame>(data);
            reportedModel ??= WireText.ModelId(frame.Model);
            if (frame.Usage is { } known)
            {
                if (known.PromptTokens < usage.InputTokens || known.CompletionTokens < usage.OutputTokens)
                {
                    throw WireText.InvalidResponse();
                }

                // A later partial usage frame must preserve the counts already reported for this request.
                usage = WireText.Usage(known.PromptTokens ?? usage.InputTokens, known.CompletionTokens ?? usage.OutputTokens);
            }

            if (frame.Choices is [])
            {
                if (frame.Usage is null)
                {
                    throw WireText.InvalidResponse();
                }

                continue;
            }

            if (reason is not null || frame.Choices is not [var choice] || choice?.Delta is null)
            {
                throw WireText.InvalidResponse();
            }

            var delta = choice.Delta;
            ValidateMessage(delta);
            refusal |= !string.IsNullOrEmpty(delta.Refusal);
            if (choice.FinishReason is not null)
            {
                reason = StopReason(choice.FinishReason, refusal);
            }

            if (!string.IsNullOrEmpty(delta.Content))
            {
                yield return new ChatUpdate.Text(delta.Content);
            }
        }

        throw IncompleteStream();
    }

    protected abstract Task<ProviderBody> OpenAsync(byte[] payload, CancellationToken cancellationToken);

    private byte[] Serialize(ChatRequest request, bool stream)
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
            MessageRole.Tool when message.ToolCallId is not null => "tool",
            _ => throw new ChatProviderException(RunProblemCode.InvalidConfiguration, "A message uses an unsupported role.")
        }, message.ToolCalls is null ? message.Text : null, ToolCalls: message.ToolCalls?.Select(call =>
            new WireToolCall(call.Id, "function", new WireFunctionCall(call.Name, call.Arguments))).ToArray(),
            ToolCallId: message.ToolCallId)).ToArray();
        var format = request.OutputFormat switch
        {
            ChatOutputFormat.JsonObject => new ResponseFormat("json_object"),
            ChatOutputFormat.JsonSchema schema => new ResponseFormat("json_schema", new SchemaFormat(schema.Name, true, schema.Schema)),
            _ => null
        };
        var tools = request.Tools?.Functions.Select(function =>
            new WireToolDefinition("function", new WireFunctionDefinition(function.Name, function.Description, function.InputSchema))).ToArray();
        var payload = new RequestBody(model, messages, stream,
            official ? request.MaxOutputTokens : null,
            official ? null : request.MaxOutputTokens,
            official && stream ? new StreamOptions(true) : null,
            official ? false : null, format, tools, official ? request.Tools?.Parallel : null);
        return JsonSerializer.SerializeToUtf8Bytes(payload, WireText.JsonOptions);
    }

    private static void ValidateMessage(WireMessage message)
    {
        if (message.Role is not (null or "assistant"))
        {
            throw WireText.InvalidResponse();
        }

        if (message.ToolCalls is { Length: > 0 } || message.FunctionCall is { ValueKind: not (JsonValueKind.Null or JsonValueKind.Undefined) })
        {
            throw WireText.UnexpectedTool();
        }
    }

    private static ToolCall ReadToolCall(WireToolCall? wire)
    {
        if (wire is not { Type: "function", Id: { } id, Function: { Name: { } name, Arguments: { } arguments } })
        {
            throw WireText.InvalidTool();
        }

        var call = new ToolCall(id, name, arguments);
        return call.HasValidIdentity() ? call : throw WireText.InvalidTool();
    }

    private static ChatStopReason StopReason(string? reason, bool refusal, bool allowTools = false) => reason switch
    {
        "tool_calls" when allowTools && !refusal => ChatStopReason.ToolCalls,
        "tool_calls" when allowTools => ChatStopReason.Refused,
        "tool_calls" or "function_call" => throw WireText.UnexpectedTool(),
        "content_filter" => ChatStopReason.Refused,
        "stop" when refusal => ChatStopReason.Refused,
        "stop" => ChatStopReason.Completed,
        "length" => ChatStopReason.Truncated,
        _ => throw WireText.InvalidResponse()
    };

    private static ChatProviderException IncompleteStream() =>
        new(RunProblemCode.IncompleteStream, "The chat stream ended without a final choice and [DONE] marker.");

    private sealed record RequestBody(string Model, WireMessage[] Messages, bool Stream, int? MaxCompletionTokens, int? MaxTokens,
        StreamOptions? StreamOptions, bool? Store, ResponseFormat? ResponseFormat, WireToolDefinition[]? Tools, bool? ParallelToolCalls);
    private sealed record StreamOptions(bool IncludeUsage);

    private sealed record ResponseFormat(string Type, SchemaFormat? JsonSchema = null);

    private sealed record SchemaFormat(string Name, bool Strict, JsonElement Schema);
    private sealed record WireMessage(string? Role, string? Content, string? Refusal = null,
        WireToolCall?[]? ToolCalls = null, JsonElement? FunctionCall = null, string? ToolCallId = null);
    private sealed record WireToolCall(string? Id, string? Type, WireFunctionCall? Function);
    private sealed record WireFunctionCall(string? Name, string? Arguments);
    private sealed record WireToolDefinition(string Type, WireFunctionDefinition Function);
    private sealed record WireFunctionDefinition(string Name, string Description, JsonElement Parameters);
    private sealed record Choice(WireMessage? Message, WireMessage? Delta, string? FinishReason);
    private sealed record Frame(string? Model, Choice?[]? Choices, UsageFrame? Usage);
    private sealed record UsageFrame(int? PromptTokens, int? CompletionTokens);
}
