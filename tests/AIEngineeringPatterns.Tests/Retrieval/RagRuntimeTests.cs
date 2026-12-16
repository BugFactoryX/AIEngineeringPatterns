namespace AIEngineeringPatterns.Tests.Retrieval;

public sealed class RagRuntimeTests
{
    private static readonly RunConfiguration Offline = new(ExecutionMode.Offline, ModelProfile.Offline(), RunLimits.Default);

    [Fact]
    public async Task AllFifteenDefaultLessonsDispatchOneFixtureRequestAndGroundTheirAnswers()
    {
        var engine = Engine(ApplicationScenarios.Mock);
        var lessons = engine.Registry.Available.Where(pattern => pattern.CategoryIds.Contains("retrieval-augmented-generation")).ToArray();

        Assert.Equal(15, lessons.Length);
        foreach (var lesson in lessons)
        {
            var plan = Assert.IsType<RunPlan>(engine.Prepare(lesson.Id, Offline).Plan);
            var outcome = await engine.ExecuteAsync(plan, null, CancellationToken.None);

            Assert.True(outcome.Status == RunStatus.Succeeded, $"{lesson.Id} returned {outcome.Status}: {outcome.Problem?.Code}");
            Assert.True(outcome.Metrics.AttemptedRequests == 1, $"{lesson.Id} did not generate a grounded answer: {outcome.Text}");
            Assert.Equal(UsageSource.Simulated, outcome.Metrics.Usage.Source);
            var answer = outcome.Value!.Value.GetProperty("answer");
            Assert.Equal("accepted", answer.GetProperty("status").GetString());
            Assert.Contains(answer.GetProperty("citation").GetProperty("id").GetString()!, outcome.Text, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task AQuestionWithoutResultsAbstainsBeforeResolvingAProvider()
    {
        var engine = Engine(_ => throw new InvalidOperationException("An empty context must not create a provider."));
        var plan = Assert.IsType<RunPlan>(engine.Prepare("basic-rag", Offline with { Question = "Moon orbit helium" }).Plan);

        var outcome = await engine.ExecuteAsync(plan, null, CancellationToken.None);

        Assert.Equal(RunStatus.Succeeded, outcome.Status);
        Assert.Equal(0, outcome.Metrics.AttemptedRequests);
        Assert.Equal(RagGrounding.Abstention, outcome.Text);
        Assert.Empty(outcome.Value!.Value.GetProperty("retrieval").GetProperty("matches").EnumerateArray());
        Assert.Equal("noHits", outcome.Value!.Value.GetProperty("context").GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, outcome.Value!.Value.GetProperty("answer").ValueKind);
    }

    [Theory]
    [InlineData("""{"citation":"partner-stock:1","value":97}""", "unknownCitation")]
    [InlineData("""{"citation":"\uD800","value":12}""", "invalidShape")]
    [InlineData("""{"citation":"harbor-stock:1","value":999}""", "unsupportedValue")]
    public async Task InvalidModelResponsesFailClosedAndNeverAppearInTheResultText(string reply, string expected)
    {
        var provider = new RecordedReply(reply);
        var engine = Engine(_ => provider);
        var plan = Assert.IsType<RunPlan>(engine.Prepare("basic-rag",
            Offline with { Question = "Harbor stock with a quoted BLUE note", ShowSources = true }).Plan);

        var result = await engine.ExecuteAsync(plan, null, CancellationToken.None);

        Assert.Equal(RunStatus.Failed, result.Status);
        Assert.Equal(RunProblemCode.CitationValidationFailed, result.Problem?.Code);
        Assert.Equal(1, result.Metrics.AttemptedRequests);
        Assert.Empty(result.Text);
        var evidence = result.Value!.Value;
        Assert.Equal(expected, evidence.GetProperty("answer").GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, evidence.GetProperty("answer").GetProperty("citation").ValueKind);
        var request = Assert.IsType<ChatRequest>(provider.Observed);
        Assert.Null(request.Tools);
        Assert.DoesNotContain("BLUE", request.Messages[1].Text, StringComparison.Ordinal);
        Assert.DoesNotContain("999", request.Messages[1].Text, StringComparison.Ordinal);
        Assert.DoesNotContain("partner-stock", request.Messages[1].Text, StringComparison.Ordinal);
    }

    [Fact]
    public void LiveSettingsAndRetrievalOptionsForUnrelatedLessonsAreRejectedAtAdmission()
    {
        var engine = Engine(_ => throw new InvalidOperationException("Admission must not create a provider."));
        var profile = ModelProfile.Live(ProviderKind.Ollama, "fixture", LiveChatProfile.Json);

        Assert.Equal(RunProblemCode.InvalidConfiguration,
            engine.Prepare("basic-rag", Offline with { Mode = ExecutionMode.Live, Profile = profile }).Problem?.Code);
        Assert.Equal(RunProblemCode.InvalidConfiguration,
            engine.Prepare("model-adapter", Offline with { Question = "Harbor stock" }).Problem?.Code);
        Assert.Equal(RunProblemCode.InvalidConfiguration,
            engine.Prepare("model-adapter", Offline with { ShowSources = true }).Problem?.Code);
        Assert.Equal(RunProblemCode.InvalidConfiguration,
            engine.Prepare("basic-rag", Offline with { Question = new string('a', RunConfiguration.MaximumQuestionLength + 1) }).Problem?.Code);
    }

    [Fact]
    public async Task CancelledRetrievalDoesNotResolveOrDispatchAProvider()
    {
        var engine = Engine(_ => throw new InvalidOperationException("A cancelled run must not create a provider."));
        var plan = Assert.IsType<RunPlan>(engine.Prepare("basic-rag", Offline).Plan);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        var result = await engine.ExecuteAsync(plan, null, cancellation.Token);

        Assert.Equal(RunStatus.Cancelled, result.Status);
        Assert.Equal(0, result.Metrics.AttemptedRequests);
    }

    private static PatternExecutionEngine Engine(Func<ModelProfile, IChatProvider> provider) => new(
        new PatternRegistry(PlannedCatalog.Load(), ApplicationScenarios.All), provider, TimeProvider.System);

    private sealed class RecordedReply(string reply) : IChatProvider
    {
        internal ChatRequest? Observed { get; private set; }

        public Task<ChatResponse> CompleteAsync(ChatRequest request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Observed = request;
            return Task.FromResult(new ChatResponse(reply, new ChatTermination(ChatStopReason.Completed, TokenUsage.Unknown)));
        }

        public IAsyncEnumerable<ChatUpdate> StreamAsync(ChatRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
