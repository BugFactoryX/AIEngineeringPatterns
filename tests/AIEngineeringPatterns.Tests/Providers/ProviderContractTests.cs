namespace AIEngineeringPatterns.Tests.Providers;

public sealed class ProviderContractTests
{
    private static readonly ChatRequest Request = new([new(MessageRole.System, "fixture system"), new(MessageRole.User, "fixture question")], 64);

    [Theory]
    [InlineData(ProviderKind.OpenAI, "https://api.openai.com/v1/chat/completions", "max_completion_tokens", "official-fixture")]
    [InlineData(ProviderKind.OpenAICompatible, "https://compatible.test/v1/chat/completions", "max_tokens", "compatible-fixture")]
    [InlineData(ProviderKind.Ollama, "http://127.0.0.1:11434/api/chat", "num_predict", "ollama-fixture")]
    public async Task BufferedAdaptersMapRolesOutputLimitsUsageAndTheirOwnCredential(
        ProviderKind kind, string uri, string limitProperty, string credential)
    {
        var payload = kind == ProviderKind.Ollama
            ? """{"model":"reported-fixture","message":{"role":"assistant","content":"fixture reply"},"done":true,"done_reason":"stop","prompt_eval_count":17,"eval_count":4}"""
            : """{"model":"reported-fixture","choices":[{"message":{"role":"assistant","content":"fixture reply"},"finish_reason":"stop"}],"usage":{"prompt_tokens":17,"completion_tokens":4}}""";
        using var transport = new ScriptedTransport(_ => Task.FromResult(Reply(payload, "application/json")));
        using var http = new HttpClient(transport, disposeHandler: false);
        using var adapters = new LiveProviderFactory(ResolveSecret, http);
        var provider = adapters.Create(Profile(kind));

        var result = await provider.CompleteAsync(Request, CancellationToken.None);

        Assert.Equal("fixture reply", result.Text);
        Assert.Equal(ChatStopReason.Completed, result.Termination.Reason);
        Assert.Equal("reported-fixture", result.Termination.ReportedModel);
        Assert.Equal(new TokenUsage(17, 4, UsageSource.Reported), result.Termination.Usage);
        Assert.Equal(uri, transport.Uri?.AbsoluteUri);
        Assert.Equal("Bearer " + credential, transport.Authorization);
        Assert.Equal(1, transport.Calls);
        using var json = JsonDocument.Parse(transport.Body);
        var document = json.RootElement;
        Assert.False(document.GetProperty("stream").GetBoolean());
        Assert.False(document.TryGetProperty(kind == ProviderKind.Ollama ? "format" : "response_format", out _));
        Assert.Equal(64,
            (kind == ProviderKind.Ollama ? document.GetProperty("options") : document).GetProperty(limitProperty).GetInt32());
        Assert.Equal("system", document.GetProperty("messages")[0].GetProperty("role").GetString());
        Assert.Equal("user", document.GetProperty("messages")[1].GetProperty("role").GetString());
    }

    [Theory]
    [InlineData(ProviderKind.OpenAI, false)]
    [InlineData(ProviderKind.OpenAI, true)]
    [InlineData(ProviderKind.OpenAICompatible, false)]
    [InlineData(ProviderKind.OpenAICompatible, true)]
    [InlineData(ProviderKind.Ollama, false)]
    [InlineData(ProviderKind.Ollama, true)]
    public async Task BufferedAdaptersSendTheProviderNativeOutputFormat(ProviderKind kind, bool schemaMode)
    {
        using var schema = JsonDocument.Parse("""{"type":"object","properties":{},"additionalProperties":false}""");
        ChatOutputFormat format = schemaMode
            ? new ChatOutputFormat.JsonSchema("fixture_schema", schema.RootElement)
            : new ChatOutputFormat.JsonObject();
        var payload = kind == ProviderKind.Ollama
            ? """{"message":{"content":"{}"},"done":true,"done_reason":"stop"}"""
            : """{"choices":[{"message":{"content":"{}"},"finish_reason":"stop"}]}""";
        using var transport = new ScriptedTransport(_ => Task.FromResult(Reply(payload, "application/json")));
        using var http = new HttpClient(transport, disposeHandler: false);
        using var adapters = new LiveProviderFactory(ResolveSecret, http);
        var provider = adapters.Create(Profile(kind));

        var response = await provider.CompleteAsync(Request with { OutputFormat = format }, CancellationToken.None);

        Assert.Equal("{}", response.Text);
        Assert.Equal(ChatStopReason.Completed, response.Termination.Reason);
        Assert.Equal(1, transport.Calls);
        using var wire = JsonDocument.Parse(transport.Body);
        if (kind == ProviderKind.Ollama)
        {
            var field = wire.RootElement.GetProperty("format");
            if (schemaMode)
            {
                Assert.True(JsonElement.DeepEquals(schema.RootElement, field));
            }
            else
            {
                Assert.Equal("json", field.GetString());
            }

            return;
        }

        var descriptor = wire.RootElement.GetProperty("response_format");
        Assert.Equal(schemaMode ? "json_schema" : "json_object", descriptor.GetProperty("type").GetString());
        if (schemaMode)
        {
            var field = descriptor.GetProperty("json_schema");
            Assert.Equal("fixture_schema", field.GetProperty("name").GetString());
            Assert.True(field.GetProperty("strict").GetBoolean());
            Assert.True(JsonElement.DeepEquals(schema.RootElement, field.GetProperty("schema")));
        }
        else
        {
            Assert.False(descriptor.TryGetProperty("json_schema", out _));
        }
    }

    [Theory]
    [InlineData(ProviderKind.OpenAI, "\n")]
    [InlineData(ProviderKind.OpenAI, "\r\n")]
    [InlineData(ProviderKind.OpenAI, "\r")]
    [InlineData(ProviderKind.OpenAICompatible, "\n")]
    [InlineData(ProviderKind.OpenAICompatible, "\r\n")]
    [InlineData(ProviderKind.OpenAICompatible, "\r")]
    [InlineData(ProviderKind.Ollama, "\n")]
    public async Task StreamingAdaptersProduceOrderedDeltasAndOneTerminalRecord(ProviderKind kind, string lineEnding)
    {
        var (payload, mime) = StreamFixture(kind, complete: true);
        var framed = payload.ReplaceLineEndings(lineEnding);
        if (lineEnding == "\r\n")
        {
            // Place a legal SSE comment's CR/LF across the reader's 4096-character buffer boundary.
            framed = ":" + new string(' ', 4094) + lineEnding + framed;
        }
        using var transport = new ScriptedTransport(_ => Task.FromResult(Reply(framed, mime)));
        using var http = new HttpClient(transport, disposeHandler: false);
        using var adapters = new LiveProviderFactory(ResolveSecret, http);
        var provider = adapters.Create(Profile(kind));

        var updates = await provider.StreamAsync(Request, CancellationToken.None).ToArrayAsync();

        Assert.Collection(updates,
            update => Assert.Equal("first ", Assert.IsType<ChatUpdate.Text>(update).Value),
            update => Assert.Equal("second", Assert.IsType<ChatUpdate.Text>(update).Value),
            update => Assert.Equal(new TokenUsage(17, 4, UsageSource.Reported), Assert.IsType<ChatUpdate.Completed>(update).Termination.Usage));
        Assert.Equal(1, transport.Calls);
        using var body = JsonDocument.Parse(transport.Body);
        Assert.True(body.RootElement.GetProperty("stream").GetBoolean());
        Assert.Equal(kind == ProviderKind.OpenAI, body.RootElement.TryGetProperty("stream_options", out _));
    }

    [Theory]
    [InlineData(ProviderKind.OpenAI)]
    [InlineData(ProviderKind.OpenAICompatible)]
    [InlineData(ProviderKind.Ollama)]
    public async Task IncompleteProtocolStreamsFailAfterTheirPartialText(ProviderKind kind)
    {
        var (payload, mime) = StreamFixture(kind, complete: false);
        using var transport = new ScriptedTransport(_ => Task.FromResult(Reply(payload, mime)));
        using var http = new HttpClient(transport, disposeHandler: false);
        using var adapters = new LiveProviderFactory(ResolveSecret, http);
        var provider = adapters.Create(Profile(kind));
        var partial = new List<ChatUpdate>();

        var error = await Assert.ThrowsAsync<ChatProviderException>(async () =>
        {
            await foreach (var update in provider.StreamAsync(Request, CancellationToken.None))
            {
                partial.Add(update);
            }
        });

        Assert.Equal(RunProblemCode.IncompleteStream, error.Code);
        Assert.Equal(2, partial.Count);
        Assert.All(partial, update => Assert.IsType<ChatUpdate.Text>(update));
    }

    [Theory]
    [InlineData(ProviderKind.OpenAI)]
    [InlineData(ProviderKind.OpenAICompatible)]
    [InlineData(ProviderKind.Ollama)]
    public async Task RateLimitDoesNotRetryOrReturnTheRawResponseBody(ProviderKind kind)
    {
        using var transport = new ScriptedTransport(_ => Task.FromResult(
            Reply("fixture only: transport body", "text/plain", HttpStatusCode.TooManyRequests)));
        using var http = new HttpClient(transport, disposeHandler: false);
        using var adapters = new LiveProviderFactory(ResolveSecret, http);
        var provider = adapters.Create(Profile(kind));

        var error = await Assert.ThrowsAsync<ChatProviderException>(() => provider.CompleteAsync(Request, CancellationToken.None));

        Assert.Equal(RunProblemCode.RateLimited, error.Code);
        Assert.DoesNotContain("transport body", error.Message);
        Assert.Equal(1, transport.Calls);
    }

    [Fact]
    public async Task OfficialAdapterMapsAnErrorWithoutReadingItsResponseBody()
    {
        var rawError = new UnreadableBody();
        using var transport = new ScriptedTransport(_ => Task.FromResult(
            new HttpResponseMessage(HttpStatusCode.Forbidden) { Content = new StreamContent(rawError) }));
        using var http = new HttpClient(transport, disposeHandler: false);
        using var adapters = new LiveProviderFactory(ResolveSecret, http);
        var provider = adapters.Create(Profile(ProviderKind.OpenAI));

        var error = await Assert.ThrowsAsync<ChatProviderException>(() => provider.CompleteAsync(Request, CancellationToken.None));

        Assert.Equal(RunProblemCode.AuthenticationFailed, error.Code);
        Assert.Equal(1, transport.Calls);
        Assert.False(rawError.WasRead);
        Assert.True(rawError.WasDisposed);
    }

    [Fact]
    public async Task CompatibleCompletionWithoutUsageRemainsUnknown()
    {
        var payload = """{"choices":[{"message":{"content":"result"},"finish_reason":"stop"}]}""";
        using var transport = new ScriptedTransport(_ => Task.FromResult(Reply(payload, "application/json")));
        using var http = new HttpClient(transport, disposeHandler: false);
        using var adapters = new LiveProviderFactory(ResolveSecret, http);

        var completion = await adapters.Create(Profile(ProviderKind.OpenAICompatible)).CompleteAsync(Request, CancellationToken.None);

        Assert.Equal(TokenUsage.Unknown, completion.Termination.Usage);
    }

    [Theory]
    [InlineData(ProviderKind.OpenAI, true)]
    [InlineData(ProviderKind.OpenAI, false)]
    [InlineData(ProviderKind.OpenAICompatible, true)]
    [InlineData(ProviderKind.OpenAICompatible, false)]
    [InlineData(ProviderKind.Ollama, true)]
    [InlineData(ProviderKind.Ollama, false)]
    public async Task BufferedAdaptersRejectAmbiguousOrForeignRoleResponses(ProviderKind kind, bool duplicate)
    {
        var message = duplicate ? """{"content":"first","content":"second"}""" : """{"role":"system","content":"fixture"}""";
        var payload = kind == ProviderKind.Ollama
            ? "{\"message\":" + message + ",\"done\":true}"
            : "{\"choices\":[{\"message\":" + message + ",\"finish_reason\":\"stop\"}]}";
        using var transport = new ScriptedTransport(_ => Task.FromResult(Reply(payload, "application/json")));
        using var http = new HttpClient(transport, disposeHandler: false);
        using var adapters = new LiveProviderFactory(ResolveSecret, http);
        var provider = adapters.Create(Profile(kind));

        var error = await Assert.ThrowsAsync<ChatProviderException>(() => provider.CompleteAsync(Request, CancellationToken.None));

        Assert.Equal(RunProblemCode.InvalidResponse, error.Code);
        Assert.Equal(1, transport.Calls);
    }

    [Theory]
    [InlineData("""{"done":true}""")]
    [InlineData("""{"done":true,"message":{}}""")]
    public async Task OllamaRejectsMissingChatContentInBothResponseModes(string payload)
    {
        using var transport = new ScriptedTransport(_ => Task.FromResult(Reply(payload, "application/json")));
        using var http = new HttpClient(transport, disposeHandler: false);
        using var adapters = new LiveProviderFactory(ResolveSecret, http);
        var provider = adapters.Create(Profile(ProviderKind.Ollama));

        var buffered = await Assert.ThrowsAsync<ChatProviderException>(() => provider.CompleteAsync(Request, CancellationToken.None));
        var streamed = await Assert.ThrowsAsync<ChatProviderException>(async () =>
            await provider.StreamAsync(Request, CancellationToken.None).ToArrayAsync());

        Assert.Equal(RunProblemCode.InvalidResponse, buffered.Code);
        Assert.Equal(RunProblemCode.InvalidResponse, streamed.Code);
        Assert.Equal(2, transport.Calls);
    }

    [Theory]
    [InlineData(ProviderKind.OpenAI)]
    [InlineData(ProviderKind.OpenAICompatible)]
    public async Task PartialUsageFramesPreserveBothReportedTokenCounts(ProviderKind kind)
    {
        const string payload = """
            data: {"choices":[{"delta":{"content":"result"},"finish_reason":"stop"}],"usage":{"prompt_tokens":17}}

            data: {"choices":[],"usage":{"completion_tokens":4}}

            data: {"choices":[],"usage":{}}

            data: [DONE]


            """;
        using var transport = new ScriptedTransport(_ => Task.FromResult(Reply(payload, "text/event-stream")));
        using var http = new HttpClient(transport, disposeHandler: false);
        using var adapters = new LiveProviderFactory(ResolveSecret, http);

        var updates = await adapters.Create(Profile(kind)).StreamAsync(Request, CancellationToken.None).ToArrayAsync();

        Assert.Collection(updates,
            update => Assert.Equal("result", Assert.IsType<ChatUpdate.Text>(update).Value),
            update => Assert.Equal(new TokenUsage(17, 4, UsageSource.Reported), Assert.IsType<ChatUpdate.Completed>(update).Termination.Usage));
    }

    [Theory]
    [InlineData(ProviderKind.OpenAI, """{"choices":[]}""")]
    [InlineData(ProviderKind.OpenAICompatible, """{"choices":[]}""")]
    [InlineData(ProviderKind.OpenAI, """{"choices":[],"usage":{"prompt_tokens":1}}""")]
    [InlineData(ProviderKind.OpenAICompatible, """{"choices":[],"usage":{"completion_tokens":1}}""")]
    public async Task InvalidUsageFramesCannotCompleteAStream(ProviderKind kind, string nextFrame)
    {
        const string firstFrame = """{"choices":[{"delta":{"content":"result"},"finish_reason":"stop"}],"usage":{"prompt_tokens":17,"completion_tokens":4}}""";
        var payload = $"data: {firstFrame}\n\ndata: {nextFrame}\n\ndata: [DONE]\n\n";
        using var transport = new ScriptedTransport(_ => Task.FromResult(Reply(payload, "text/event-stream")));
        using var http = new HttpClient(transport, disposeHandler: false);
        using var adapters = new LiveProviderFactory(ResolveSecret, http);
        var provider = adapters.Create(Profile(kind));
        var updates = new List<ChatUpdate>();

        var error = await Assert.ThrowsAsync<ChatProviderException>(async () =>
        {
            await foreach (var update in provider.StreamAsync(Request, CancellationToken.None))
            {
                updates.Add(update);
            }
        });

        Assert.Equal(RunProblemCode.InvalidResponse, error.Code);
        Assert.Equal("result", Assert.IsType<ChatUpdate.Text>(Assert.Single(updates)).Value);
    }

    [Theory]
    [InlineData(ProviderKind.OpenAI)]
    [InlineData(ProviderKind.OpenAICompatible)]
    public async Task StreamingRejectsEvenAMalformedDeprecatedFunctionProposal(ProviderKind kind)
    {
        const string payload = "data: {\"choices\":[{\"delta\":{\"function_call\":\"fixture\"},\"finish_reason\":\"stop\"}]}\n\ndata: [DONE]\n\n";
        using var transport = new ScriptedTransport(_ => Task.FromResult(Reply(payload, "text/event-stream")));
        using var http = new HttpClient(transport, disposeHandler: false);
        using var adapters = new LiveProviderFactory(ResolveSecret, http);
        var provider = adapters.Create(Profile(kind));

        var error = await Assert.ThrowsAsync<ChatProviderException>(async () =>
            await provider.StreamAsync(Request, CancellationToken.None).ToArrayAsync());

        Assert.Equal(RunProblemCode.UnexpectedToolCall, error.Code);
    }

    [Fact]
    public async Task UnrequestedToolProposalFailsWithATypedError()
    {
        var payload = """{"choices":[{"message":{"content":null,"tool_calls":[{}]},"finish_reason":"tool_calls"}]}""";
        using var transport = new ScriptedTransport(_ => Task.FromResult(Reply(payload, "application/json")));
        using var http = new HttpClient(transport, disposeHandler: false);
        using var adapters = new LiveProviderFactory(ResolveSecret, http);

        var error = await Assert.ThrowsAsync<ChatProviderException>(() =>
            adapters.Create(Profile(ProviderKind.OpenAI)).CompleteAsync(Request, CancellationToken.None));

        Assert.Equal(RunProblemCode.UnexpectedToolCall, error.Code);
    }

    [Fact]
    public async Task RefusalIsDistinctFromABufferedSuccess()
    {
        var payload = """{"choices":[{"message":{"content":null,"refusal":"fixture refusal"},"finish_reason":"stop"}]}""";
        using var transport = new ScriptedTransport(_ => Task.FromResult(Reply(payload, "application/json")));
        using var http = new HttpClient(transport, disposeHandler: false);
        using var adapters = new LiveProviderFactory(ResolveSecret, http);

        var completion = await adapters.Create(Profile(ProviderKind.OpenAI)).CompleteAsync(Request, CancellationToken.None);

        Assert.Equal(ChatStopReason.Refused, completion.Termination.Reason);
        Assert.Empty(completion.Text);
    }

    [Theory]
    [InlineData(ProviderKind.OpenAI)]
    [InlineData(ProviderKind.Ollama)]
    public async Task CancellationReachesTheActualHttpTransport(ProviderKind kind)
    {
        using var caller = new CancellationTokenSource();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var response = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var transport = new ScriptedTransport(token =>
        {
            started.SetResult();
            return response.Task.WaitAsync(token);
        });
        using var http = new HttpClient(transport, disposeHandler: false);
        using var adapters = new LiveProviderFactory(ResolveSecret, http);
        var provider = adapters.Create(Profile(kind));

        var pending = provider.CompleteAsync(Request, caller.Token);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        caller.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending);
        Assert.Equal(1, transport.Calls);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void LiveTransportBypassesProxiesForLoopbackAndDisablesRedirectsAndCookies(bool loopback, bool useProxy)
    {
        using var handler = LiveProviderFactory.CreateHandler(loopback);

        Assert.Equal(useProxy, handler.UseProxy);
        Assert.False(handler.AllowAutoRedirect);
        Assert.False(handler.UseCookies);
    }

    [Theory]
    [InlineData(ProviderKind.OpenAI)]
    [InlineData(ProviderKind.OpenAICompatible)]
    [InlineData(ProviderKind.Ollama)]
    public async Task BufferedAdaptersSendDefinitionsAndCorrelateToolResults(ProviderKind kind)
    {
        const string officialProposal = """
            {"model":"fixture","choices":[{"message":{"tool_calls":[{"id":"fixture_call","type":"function","function":{"name":"lookup_product","arguments":"{\"sku\":\"KIT-1042\"}"}}]},"finish_reason":"tool_calls"}]}
            """;
        const string nativeProposal = """
            {"model":"fixture","message":{"role":"assistant","tool_calls":[{"function":{"name":"lookup_product","arguments":{"sku":"KIT-1042"}}}]},"done":true,"done_reason":"stop"}
            """;
        const string officialFinal = """{"choices":[{"message":{"content":"Stock received."},"finish_reason":"stop"}]}""";
        const string nativeFinal = """{"message":{"content":"Stock received."},"done":true,"done_reason":"stop"}""";
        var native = kind == ProviderKind.Ollama;
        var payloads = new Queue<string>(native ? [nativeProposal, nativeFinal] : [officialProposal, officialFinal]);
        using var transport = new ScriptedTransport(_ => Task.FromResult(Reply(payloads.Dequeue(), "application/json")));
        using var http = new HttpClient(transport, disposeHandler: false);
        using var adapters = new LiveProviderFactory(ResolveSecret, http);
        var provider = adapters.Create(Profile(kind, LiveChatProfile.Tools));
        using var schema = JsonDocument.Parse("""{"type":"object","properties":{"sku":{"type":"string"}},"required":["sku"]}""");
        var offer = new ToolOffer([new ToolSignature("lookup_product", "Read product stock.", schema.RootElement)], parallel: true);

        var proposed = await provider.CompleteAsync(Request with { Tools = offer }, CancellationToken.None);

        Assert.Equal(ChatStopReason.ToolCalls, proposed.Termination.Reason);
        var call = Assert.Single(proposed.ToolCalls!);
        Assert.Equal(native ? "ollama-2-0" : "fixture_call", call.Id);
        Assert.Equal(!native, call.HasProviderId);
        Assert.Equal("lookup_product", call.Name);
        Assert.Equal("""{"sku":"KIT-1042"}""", call.Arguments);
        using var request = JsonDocument.Parse(transport.Body);
        var definition = request.RootElement.GetProperty("tools")[0];
        Assert.Equal("function", definition.GetProperty("type").GetString());
        Assert.Equal(call.Name, definition.GetProperty("function").GetProperty("name").GetString());
        Assert.True(JsonElement.DeepEquals(schema.RootElement, definition.GetProperty("function").GetProperty("parameters")));
        if (kind == ProviderKind.OpenAI)
        {
            Assert.True(request.RootElement.GetProperty("parallel_tool_calls").GetBoolean());
        }

        ChatMessage[] history =
        [
            .. Request.Messages,
            new ChatMessage(MessageRole.Assistant, "", [call]),
            new ChatMessage(MessageRole.Tool, """{"result":{"sellable":12}}""", ToolCallId: call.HasProviderId ? call.Id : null, ToolName: call.Name)
        ];
        var final = await provider.CompleteAsync(Request with { Messages = history }, CancellationToken.None);

        Assert.Equal("Stock received.", final.Text);
        Assert.Equal(ChatStopReason.Completed, final.Termination.Reason);
        Assert.Null(final.ToolCalls);
        using var followUp = JsonDocument.Parse(transport.Body);
        Assert.False(followUp.RootElement.TryGetProperty("tools", out _));
        var messages = followUp.RootElement.GetProperty("messages");
        var arguments = messages[2].GetProperty("tool_calls")[0].GetProperty("function").GetProperty("arguments");
        Assert.Equal("tool", messages[3].GetProperty("role").GetString());
        Assert.Equal("""{"result":{"sellable":12}}""", messages[3].GetProperty("content").GetString());
        if (native)
        {
            Assert.Equal("KIT-1042", arguments.GetProperty("sku").GetString());
            Assert.Equal(call.Name, messages[3].GetProperty("tool_name").GetString());
            Assert.False(messages[2].GetProperty("tool_calls")[0].TryGetProperty("id", out _));
            Assert.False(messages[3].TryGetProperty("tool_call_id", out _));
        }
        else
        {
            Assert.Equal(call.Arguments, arguments.GetString());
            Assert.Equal(call.Id, messages[3].GetProperty("tool_call_id").GetString());
        }

        Assert.Equal(2, transport.Calls);
    }

    [Theory]
    [InlineData(ProviderKind.OpenAI)]
    [InlineData(ProviderKind.OpenAICompatible)]
    [InlineData(ProviderKind.Ollama)]
    public async Task ToolAdaptersRejectMalformedNativeProposals(ProviderKind kind)
    {
        var payload = kind == ProviderKind.Ollama
            ? """{"message":{"tool_calls":[{"function":{"arguments":{}}}]},"done":true,"done_reason":"stop"}"""
            : """{"choices":[{"message":{"tool_calls":[{"id":"bad call id","type":"function","function":{"name":"lookup_product","arguments":"{}"}}]},"finish_reason":"tool_calls"}]}""";
        using var transport = new ScriptedTransport(_ => Task.FromResult(Reply(payload, "application/json")));
        using var http = new HttpClient(transport, disposeHandler: false);
        using var adapters = new LiveProviderFactory(ResolveSecret, http);
        var provider = adapters.Create(Profile(kind, LiveChatProfile.Tools));
        var schema = JsonSerializer.SerializeToElement(new { type = "object" });
        var request = Request with { Tools = new ToolOffer([new ToolSignature("lookup_product", "Fixture tool.", schema)]) };

        var error = await Assert.ThrowsAsync<ChatProviderException>(() => provider.CompleteAsync(request, CancellationToken.None));

        Assert.Equal(RunProblemCode.InvalidToolCall, error.Code);
        Assert.Equal(1, transport.Calls);
    }

    [Fact]
    public async Task NativeOllamaPreservesDistinctProviderIdsForCallsWithTheSameName()
    {
        const string proposed = """
            {"message":{"tool_calls":[{"id":"native-east","function":{"name":"lookup_product","arguments":{"sku":"KIT-1042"}}},
            {"id":"native-west","function":{"name":"lookup_product","arguments":{"sku":"KIT-2084"}}}]},"done":true,"done_reason":"stop"}
            """;
        const string final = """{"message":{"content":"Both received."},"done":true,"done_reason":"stop"}""";
        var payloads = new Queue<string>([proposed, final]);
        using var transport = new ScriptedTransport(_ => Task.FromResult(Reply(payloads.Dequeue(), "application/json")));
        using var http = new HttpClient(transport, disposeHandler: false);
        using var adapters = new LiveProviderFactory(ResolveSecret, http);
        var provider = adapters.Create(Profile(ProviderKind.Ollama, LiveChatProfile.Tools));
        var schema = JsonSerializer.SerializeToElement(new { type = "object" });
        var offer = new ToolOffer([new ToolSignature("lookup_product", "Read product stock.", schema)], parallel: true);
        var proposal = await provider.CompleteAsync(Request with { Tools = offer }, CancellationToken.None);
        var calls = proposal.ToolCalls!;
        Assert.All(calls, call => Assert.True(call.HasProviderId));
        Assert.Equal(new[] { "native-east", "native-west" }, calls.Select(call => call.Id));
        ChatMessage[] history =
        [
            .. Request.Messages,
            new ChatMessage(MessageRole.Assistant, "", calls),
            .. calls.Select(call => new ChatMessage(MessageRole.Tool, """{"sellable":12}""", ToolCallId: call.Id, ToolName: call.Name))
        ];

        var response = await provider.CompleteAsync(Request with { Messages = history }, CancellationToken.None);

        Assert.Equal("Both received.", response.Text);
        using var captured = JsonDocument.Parse(transport.Body);
        var messages = captured.RootElement.GetProperty("messages");
        var assistant = messages[2].GetProperty("tool_calls");
        Assert.Equal("native-east", assistant[0].GetProperty("id").GetString());
        Assert.Equal("native-west", assistant[1].GetProperty("id").GetString());
        Assert.Equal("native-east", messages[3].GetProperty("tool_call_id").GetString());
        Assert.Equal("native-west", messages[4].GetProperty("tool_call_id").GetString());
    }

    private static HttpResponseMessage Reply(string payload, string mime, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(payload, Encoding.UTF8, mime) };

    private static ModelProfile Profile(ProviderKind kind, LiveChatProfile profile = LiveChatProfile.Streaming) => ModelProfile.Live(kind, "fixture-model", profile,
        kind == ProviderKind.OpenAICompatible ? "https://compatible.test/v1" : null);

    private static string? ResolveSecret(string name) => name switch
    {
        "OPENAI_API_KEY" => "official-fixture",
        "AIPATTERNS_COMPATIBLE_API_KEY" => "compatible-fixture",
        "AIPATTERNS_OLLAMA_API_KEY" => "ollama-fixture",
        _ => null
    };

    private static (string Payload, string Mime) StreamFixture(ProviderKind kind, bool complete)
    {
        if (kind == ProviderKind.Ollama)
        {
            const string deltas = """
                {"model":"fixture","message":{"content":"first "},"done":false}
                {"model":"fixture","message":{"content":"second"},"done":false}
                """;
            const string final = """{"model":"fixture","message":{"content":""},"done":true,"done_reason":"stop","prompt_eval_count":17,"eval_count":4}""";
            return (complete ? deltas + "\n" + final + "\n" : deltas + "\n", "application/x-ndjson");
        }

        const string events = """
            : heartbeat

            data: {"model":"fixture","choices":[{"delta":{"content":"first "},"finish_reason":null}]}

            data: {"model":"fixture","choices":[{"delta":{"content":"second"},"finish_reason":null}]}

            data: {"model":"fixture","choices":[{"delta":{},"finish_reason":"stop"}]}

            data: {"model":"fixture","choices":[],"usage":{"prompt_tokens":17,"completion_tokens":4}}
            """;
        return (events + (complete ? "\n\ndata: [DONE]\n\n" : "\n\n"), "text/event-stream");
    }

    private sealed class UnreadableBody : Stream
    {
        public bool WasRead { get; private set; }

        public bool WasDisposed { get; private set; }

        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override int Read(byte[] buffer, int offset, int count) => throw UnexpectedRead();

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
            ValueTask.FromException<int>(UnexpectedRead());

        public override void Flush() => throw new NotSupportedException();

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        protected override void Dispose(bool disposing)
        {
            WasDisposed |= disposing;
            base.Dispose(disposing);
        }

        private IOException UnexpectedRead()
        {
            WasRead = true;
            return new IOException("The provider must not read the error body.");
        }
    }

    private sealed class ScriptedTransport(Func<CancellationToken, Task<HttpResponseMessage>> respond) : HttpMessageHandler
    {
        public int Calls { get; private set; }

        public Uri? Uri { get; private set; }

        public string? Authorization { get; private set; }

        public string Body { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            Uri = request.RequestUri;
            Authorization = request.Headers.Authorization?.ToString();
            Body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            return await respond(cancellationToken);
        }
    }
}
