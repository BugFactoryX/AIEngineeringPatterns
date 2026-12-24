namespace AIEngineeringPatterns.Patterns.LlmIntegration;

public sealed class DeterministicMockProvider(ModelProfile profile, Func<ChatRequest, ChatResponse?>? additionalFixture = null) : IChatProvider
{
    private static readonly string[] ReplyParts =
    [
        "Least privilege ",
        "limits what a component can access, ",
        "reducing the impact of mistakes and misuse."
    ];

    private static readonly FixtureExchange[] Exchanges = PatternDemos.Lessons.SelectMany(lesson => lesson.Exchanges).ToArray();
    private const int SimulatedInputTokens = 24;
    private const int SimulatedOutputTokens = 18;

    public Task<ChatResponse> CompleteAsync(ChatRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var specialized = ToolDemos.Reply(request, profile.Model) ?? RagGrounding.ReplyToFixture(request, profile.Model) ??
            MemoryChat.ReplyToFixture(request, profile.Model) ??
            additionalFixture?.Invoke(request);
        if (specialized is not null)
        {
            return Task.FromResult(specialized);
        }

        var fixture = Exchanges.FirstOrDefault(exchange => exchange.Matches(request));
        if (fixture is not null)
        {
            var outputTokens = (Encoding.UTF8.GetByteCount(fixture.Reply) + 3) / 4;
            var inputTokens = request.Messages.Sum(message => (Encoding.UTF8.GetByteCount(message.Text) + 3) / 4);
            var output = Math.Min(outputTokens, request.MaxOutputTokens);
            var truncated = output < outputTokens;
            var reply = truncated ? fixture.Reply[..Math.Min(output, fixture.Reply.Length)] : fixture.Reply;
            var usage = new TokenUsage(inputTokens, output, UsageSource.Simulated);
            return Task.FromResult(new ChatResponse(reply,
                new ChatTermination(truncated ? ChatStopReason.Truncated : ChatStopReason.Completed, usage, profile.Model)));
        }

        var termination = Resolve(request, cancellationToken);
        var text = termination.Reason == ChatStopReason.Truncated
            ? ReplyParts[0][..Math.Min(request.MaxOutputTokens, ReplyParts[0].Length)] : string.Concat(ReplyParts);
        return Task.FromResult(new ChatResponse(text, termination));
    }

    public IAsyncEnumerable<ChatUpdate> StreamAsync(ChatRequest request, CancellationToken cancellationToken)
    {
        if (profile.Capabilities.Streaming != CapabilityStatus.Supported)
        {
            throw new ChatProviderException(RunProblemCode.UnsupportedCapability, "This fixture model only supports buffered text.");
        }

        var termination = Resolve(request, cancellationToken);
        var parts = termination.Reason == ChatStopReason.Truncated
            ? [ReplyParts[0][..Math.Min(request.MaxOutputTokens, ReplyParts[0].Length)]] : ReplyParts;
        return parts.Select(part => (ChatUpdate)new ChatUpdate.Text(part))
            .Append(new ChatUpdate.Completed(termination))
            .ToAsyncEnumerable();
    }

    private ChatTermination Resolve(ChatRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (request.OutputFormat is not null || request.Tools is not null || !request.Messages.SequenceEqual(LlmIntegrationDemos.FixtureMessages))
        {
            throw new ChatProviderException(RunProblemCode.ProviderRejected, "The fixture only accepts the documented synthetic message sequence.");
        }

        var output = Math.Min(request.MaxOutputTokens, SimulatedOutputTokens);
        var reason = output < SimulatedOutputTokens ? ChatStopReason.Truncated : ChatStopReason.Completed;
        return new ChatTermination(reason, new TokenUsage(SimulatedInputTokens, output, UsageSource.Simulated), profile.Model);
    }
}
