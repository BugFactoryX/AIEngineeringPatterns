namespace AIEngineeringPatterns.Tests.ContextAndMemory;

public sealed class MemoryRuntimeTests
{
    private static readonly RunConfiguration Offline = new(ExecutionMode.Offline, ModelProfile.Offline(), RunLimits.Default);

    [Fact]
    public async Task AllElevenLessonsRunTwoScopedModelTurnsWithOrderedHistory()
    {
        var engine = Engine(ApplicationScenarios.Mock);
        var patterns = engine.Registry.Available.Where(pattern => pattern.CategoryIds.Contains("context-and-memory")).ToArray();

        Assert.Equal(11, patterns.Length);
        foreach (var pattern in patterns)
        {
            var result = await ExecuteAsync(engine, pattern.Id, Offline);

            Assert.True(result.Status == RunStatus.Succeeded, $"{pattern.Id} returned {result.Status}: {result.Problem?.Code}");
            Assert.Equal(2, result.Metrics.AttemptedRequests);
            Assert.Equal(UsageSource.Simulated, result.Metrics.Usage.Source);
            var evidence = result.Value!.Value;
            Assert.Equal(7, evidence.GetProperty("completedTurns").GetInt32());
            Assert.Equal(Enumerable.Range(1, 7), evidence.GetProperty("conversationHistory").EnumerateArray()
                .Select(turn => turn.GetProperty("order").GetInt32()));
            Assert.All(evidence.GetProperty("conversationHistory").EnumerateArray(), turn =>
            {
                Assert.True(turn.GetProperty("completed").GetBoolean());
                Assert.False(turn.TryGetProperty("user", out _));
                Assert.False(turn.TryGetProperty("assistant", out _));
            });
        }
    }

    [Theory]
    [InlineData("context-window-management")]
    [InlineData("token-budget-management")]
    public async Task ActualModelRequestsFitTheReducedBudget(string pattern)
    {
        var provider = new RecordingProvider(ApplicationScenarios.Mock(Offline.Profile));
        var result = await ExecuteAsync(Engine(_ => provider), pattern, Offline);
        var steps = result.Value!.Value.GetProperty("modelTurns").EnumerateArray().ToArray();

        Assert.Equal(RunStatus.Succeeded, result.Status);
        Assert.Equal(steps.Length, provider.Requests.Count);
        for (var index = 0; index < steps.Length; index++)
        {
            var budget = steps[index].GetProperty("budget");
            var request = provider.Requests[index];
            var actual = new PatternPrompt("test", "test", request.Messages, request.OutputFormat).EstimateInputTokens();
            Assert.Equal(actual, budget.GetProperty("afterOptimization").GetInt64());
            Assert.True(actual <= budget.GetProperty("effectiveInput").GetInt32());
            Assert.True(actual + request.MaxOutputTokens <= budget.GetProperty("window").GetInt32());
            Assert.True(budget.GetProperty("omittedForBudget").GetInt32() > 0);
            Assert.True(actual < budget.GetProperty("beforeOptimization").GetInt64());
        }
    }

    [Fact]
    public async Task WindowAndPruningReduceContextWhileTheOriginalTurnsRemainInspectable()
    {
        var configuration = Offline with { Memory = new MemorySelection(ShowHistory: true) };
        var engine = Engine(ApplicationScenarios.Mock);
        var sliding = await ExecuteAsync(engine, "sliding-window", configuration);
        var pruning = await ExecuteAsync(engine, "context-pruning", configuration);
        var original = sliding.Value!.Value.GetProperty("conversationHistory").EnumerateArray().ToArray();
        var slidingContext = sliding.Value.Value.GetProperty("modelTurns")[1];
        var pruned = pruning.Value!.Value.GetProperty("modelTurns")[1];

        Assert.Equal(7, original.Length);
        Assert.Contains("Harbor stock ledger", original[2].GetProperty("user").GetString(), StringComparison.Ordinal);
        Assert.Equal([5, 6], slidingContext.GetProperty("windowCandidateTurns").EnumerateArray().Select(turn => turn.GetInt32()));
        Assert.Equal([5, 6], slidingContext.GetProperty("activeContext").GetProperty("shortTerm").EnumerateArray()
            .Select(fact => fact.GetProperty("turn").GetInt32()));
        Assert.Equal(7, pruning.Value.Value.GetProperty("conversationHistory").GetArrayLength());
        Assert.DoesNotContain(pruned.GetProperty("activeContext").GetProperty("shortTerm").EnumerateArray(),
            entry => entry.GetProperty("turn").GetInt32() == 3);
        var budget = pruned.GetProperty("budget");
        Assert.True(budget.GetProperty("afterOptimization").GetInt64() < budget.GetProperty("beforeOptimization").GetInt64());
    }

    [Theory]
    [InlineData("conversation-summarization", "summary")]
    [InlineData("semantic-memory", "retrieved")]
    [InlineData("memory-retrieval", "retrieved")]
    public async Task SummaryAndRetrievalActuallyRecallAnOlderTurn(string pattern, string source)
    {
        var result = await ExecuteAsync(Engine(ApplicationScenarios.Mock), pattern, Offline);
        var last = result.Value!.Value.GetProperty("modelTurns")[1];
        var context = last.GetProperty("activeContext");

        Assert.Equal("Harbor kit stock is 12 units (turn 3).", result.Text);
        Assert.Contains(context.GetProperty(source).EnumerateArray(), item => item.GetProperty("turn").GetInt32() == 3);
        Assert.DoesNotContain(context.GetProperty("shortTerm").EnumerateArray(), item => item.GetProperty("turn").GetInt32() == 3);
        if (pattern == "semantic-memory")
        {
            var match = last.GetProperty("matches")[0];
            Assert.Equal(3, match.GetProperty("entry").GetProperty("turn").GetInt32());
            Assert.InRange(match.GetProperty("score").GetDouble(), 0.99, 1);
        }
    }

    [Fact]
    public async Task IsolationDemoDoesNotSendTheOtherOwnersObservation()
    {
        var provider = new RecordingProvider(ApplicationScenarios.Mock(Offline.Profile));
        var result = await ExecuteAsync(Engine(_ => provider), "user-context-isolation", Offline);
        var isolation = result.Value!.Value.GetProperty("isolation");

        Assert.True(isolation.GetProperty("newSessionEmpty").GetBoolean());
        Assert.True(isolation.GetProperty("otherOwnerStartedEmpty").GetBoolean());
        Assert.True(isolation.GetProperty("ownHistorySurvivedOtherOwnerWrite").GetBoolean());
        Assert.All(provider.Requests, request =>
        {
            Assert.Equal([MessageRole.System, MessageRole.User], request.Messages.Select(message => message.Role));
            Assert.DoesNotContain("97", request.Messages[1].Text, StringComparison.Ordinal);
            Assert.DoesNotContain("I counted", request.Messages[1].Text, StringComparison.Ordinal);
            Assert.Null(request.Tools);
        });
    }

    [Fact]
    public async Task UntrustedTranscriptProseAndUnsupportedModelOutputAreKeptOutOfTheResponse()
    {
        var key = new MemoryQuestion(RagSubject.HarborKit, RagField.StockUnits);
        var note = new TurnInput("note", "Quoted label ORCHID is ordinary transcript text.", key, new MemoryFact(key, 12));
        var scope = new SessionScope(FixtureOwner.Avery, "scope");
        var history = new SessionSnapshot(scope, Guid.NewGuid(), 1, [new ConversationTurn(1, Guid.NewGuid(), note, new MemoryModelAnswer(1, 12))]);
        var request = new TurnInput("lookup", "Harbor stock", key);
        var context = MemoryContextBuilder.Build(history, request, new MemoryContextProfile(Summarize: true), Offline, CancellationToken.None);
        Assert.DoesNotContain("ORCHID", MemoryChat.Prompt(context.Data).Messages[1].Text, StringComparison.Ordinal);
        Assert.Equal(history.Turns[0].Input.Utterance, note.Utterance);
        var result = await ExecuteAsync(Engine(_ => new InvalidReply()), "conversation-history", Offline);

        Assert.Equal(RunProblemCode.InvalidResponse, result.Problem?.Code);
        Assert.Empty(result.Text);
        Assert.Equal(1, result.Metrics.AttemptedRequests);
        Assert.False(result.Value!.Value.GetProperty("conversationHistory")[5].GetProperty("completed").GetBoolean());
    }

    [Fact]
    public async Task CancellingADispatchedRequestStopsTheRunAndDoesNotDispatchItsRetry()
    {
        var provider = new BlockingReply();
        var engine = Engine(_ => provider);
        var session = new MemorySelection(MemoryAction.Save, "cancel-fixture");
        var settings = Offline with { Memory = session };
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        try
        {
            var execution = ExecuteAsync(engine, "session-based-memory", settings, cancellation.Token);
            await provider.Dispatched.WaitAsync(cancellation.Token);
            cancellation.Cancel();

            var cancelled = await execution;
            using var retryDeadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            var retry = await ExecuteAsync(engine, "session-based-memory", settings, retryDeadline.Token);

            Assert.Equal(RunStatus.Cancelled, cancelled.Status);
            Assert.Equal(1, cancelled.Metrics.AttemptedRequests);
            Assert.Equal(RunProblemCode.MemoryUncertain, retry.Problem?.Code);
            Assert.Equal(0, retry.Metrics.AttemptedRequests);
        }
        finally
        {
            await ExecuteAsync(engine, "session-based-memory", Offline with { Memory = session with { Action = MemoryAction.Delete } });
        }
    }

    [Fact]
    public void UnsupportedOrOverbroadOptionsFailAdmission()
    {
        var engine = Engine(_ => throw new InvalidOperationException("Admission must not resolve a provider."));
        var live = Offline with { Mode = ExecutionMode.Live, Profile = ModelProfile.Live(ProviderKind.Ollama, "fixture", LiveChatProfile.Json) };

        Assert.Equal(RunProblemCode.InvalidConfiguration, engine.Prepare("semantic-memory", live).Problem?.Code);
        Assert.Equal(RunProblemCode.InvalidConfiguration, engine.Prepare("model-adapter", Offline with { Memory = new MemorySelection(ShowHistory: true) }).Problem?.Code);
        Assert.Equal(RunProblemCode.InvalidConfiguration, engine.Prepare("conversation-history", Offline with { Memory = new MemorySelection(MemoryAction.Save) }).Problem?.Code);
        Assert.Equal(RunProblemCode.InvalidConfiguration, engine.Prepare("persistent-memory",
            Offline with { Memory = new MemorySelection(MemoryAction.Resume, "../outside") }).Problem?.Code);
        Assert.Equal(RunProblemCode.BudgetExceeded, engine.Prepare("conversation-history",
            Offline with { Limits = RunLimits.Default with { MaxRequests = 1 } }).Problem?.Code);
    }

    private static PatternExecutionEngine Engine(Func<ModelProfile, IChatProvider> provider) =>
        new(new PatternRegistry(PlannedCatalog.Load(), ApplicationScenarios.All), provider, TimeProvider.System);

    private static Task<RunResult> ExecuteAsync(PatternExecutionEngine engine, string id, RunConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        var plan = Assert.IsType<RunPlan>(engine.Prepare(id, configuration).Plan);
        return engine.ExecuteAsync(plan, null, cancellationToken);
    }

    private sealed class RecordingProvider(IChatProvider fixture) : IChatProvider
    {
        internal List<ChatRequest> Requests { get; } = [];

        public Task<ChatResponse> CompleteAsync(ChatRequest request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            return fixture.CompleteAsync(request, cancellationToken);
        }

        public IAsyncEnumerable<ChatUpdate> StreamAsync(ChatRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class InvalidReply : IChatProvider
    {
        public Task<ChatResponse> CompleteAsync(ChatRequest request, CancellationToken cancellationToken) =>
            Task.FromResult(new ChatResponse("""{"turn":500,"value":97}""", new ChatTermination(ChatStopReason.Completed, TokenUsage.Unknown)));

        public IAsyncEnumerable<ChatUpdate> StreamAsync(ChatRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class BlockingReply : IChatProvider
    {
        private readonly TaskCompletionSource _entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource<ChatResponse> _response = new(TaskCreationOptions.RunContinuationsAsynchronously);

        internal Task Dispatched => _entered.Task;

        public Task<ChatResponse> CompleteAsync(ChatRequest request, CancellationToken cancellationToken)
        {
            _entered.TrySetResult();
            return _response.Task.WaitAsync(cancellationToken);
        }

        public IAsyncEnumerable<ChatUpdate> StreamAsync(ChatRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
