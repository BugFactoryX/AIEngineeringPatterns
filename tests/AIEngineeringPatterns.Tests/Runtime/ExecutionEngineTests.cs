namespace AIEngineeringPatterns.Tests.Runtime;

public sealed class ExecutionEngineTests
{
    [Theory]
    [InlineData("provider-abstraction", 0)]
    [InlineData("model-adapter", 0)]
    [InlineData("streaming-responses", 3)]
    public async Task AvailableOfflineScenariosProduceTheSyntheticResponse(string id, int expectedChunks)
    {
        var engine = CreateEngine(profile => new DeterministicMockProvider(profile));
        var plan = Assert.IsType<RunPlan>(engine.Prepare(id, Offline()).Plan);
        var deltas = new List<string>();

        var result = await engine.ExecuteAsync(plan, deltas.Add, CancellationToken.None);

        Assert.Equal(RunStatus.Succeeded, result.Status);
        Assert.Equal(ExecutionMode.Offline, result.Mode);
        Assert.Equal("Least privilege limits what a component can access, reducing the impact of mistakes and misuse.", result.Text);
        Assert.Equal(expectedChunks, result.Metrics.ResponseChunks);
        Assert.Equal(expectedChunks, deltas.Count);
        Assert.Equal(expectedChunks > 0, result.Metrics.FirstTextMilliseconds.HasValue);
        Assert.Equal(42, result.Metrics.Usage.TotalTokens);
        Assert.Equal(UsageSource.Simulated, result.Metrics.Usage.Source);
        Assert.Null(result.Metrics.EstimatedCostUsd);
    }

    [Fact]
    public void AdmissionRejectsPlannedWorkUnknownCapabilitiesAndMissingCostBounds()
    {
        var engine = CreateEngine(_ => throw new InvalidOperationException("Admission must not resolve a provider."));
        var fixtureText = new RunConfiguration(ExecutionMode.Offline, ModelProfile.Offline(ModelProfile.TextFixture), RunLimits.Default);
        var remoteText = ModelProfile.Live(ProviderKind.OpenAI, "fixture-model", LiveChatProfile.Text);
        var live = new RunConfiguration(ExecutionMode.Live, remoteText, RunLimits.Default);

        Assert.Equal(RunProblemCode.PatternPlanned, engine.Prepare("model-fallback", Offline()).Problem?.Code);
        Assert.Equal(RunProblemCode.UnsupportedCapability, engine.Prepare("streaming-responses", fixtureText).Problem?.Code);
        Assert.Equal(RunProblemCode.UnknownCapability, engine.Prepare("streaming-responses", live).Problem?.Code);
        Assert.Equal(RunProblemCode.InvalidConfiguration, engine.Prepare("provider-abstraction", live).Problem?.Code);
        var mixed = live with { Mode = ExecutionMode.Offline };
        Assert.Equal(RunProblemCode.InvalidConfiguration, engine.Prepare("provider-abstraction", mixed).Problem?.Code);
    }

    [Fact]
    public void AdmissionRejectsMissingConfigurationAndInvalidRegisteredMessages()
    {
        var engine = CreateEngine(_ => throw new InvalidOperationException("Admission must not resolve a provider."));
        Assert.Equal(RunProblemCode.PatternNotFound, engine.Prepare(null!, Offline()).Problem?.Code);
        Assert.Equal(RunProblemCode.InvalidConfiguration, engine.Prepare("provider-abstraction", null!).Problem?.Code);
        Assert.Equal(RunProblemCode.InvalidConfiguration, engine.Prepare("provider-abstraction", Offline() with { Limits = null! }).Problem?.Code);

        var catalog = new PatternCatalog([new PatternCategory("fixture", "Fixture")],
            [new PatternDescriptor("example", "Example", ["fixture"], PatternStatus.Available)]);
        var scenario = new PatternScenario("example", "Exercise registration.", ChatOperation.Completion,
            [new ChatMessage(MessageRole.User, "fixture")]);

        Assert.Throws<ArgumentException>(() => new PatternRegistry(catalog, [scenario with { Messages = [null!] }]));
        Assert.Throws<ArgumentException>(() => new PatternRegistry(catalog, [scenario with
        {
            Messages = [new ChatMessage(MessageRole.Assistant, null!, [new ToolCall("call", "fixture", "{}")])]
        }]));
    }

    [Fact]
    public void RegisteredToolHistoryIsAnImmutablePromptSnapshot()
    {
        var catalog = new PatternCatalog([new PatternCategory("fixture", "Fixture")],
            [new PatternDescriptor("example", "Example", ["fixture"], PatternStatus.Available)]);
        var proposals = new List<ToolCall> { new("call", "fixture", "{}") };
        var scenario = new PatternScenario("example", "Exercise registration.", ChatOperation.Completion,
        [
            new ChatMessage(MessageRole.User, "fixture"),
            new ChatMessage(MessageRole.Assistant, string.Empty, proposals),
            new ChatMessage(MessageRole.Tool, "{}", ToolCallId: "call", ToolName: "fixture")
        ]);
        var engine = new PatternExecutionEngine(new PatternRegistry(catalog, [scenario]), _ => throw new InvalidOperationException(), TimeProvider.System);
        var plan = Assert.IsType<RunPlan>(engine.Prepare("example", Offline()).Plan);
        var fingerprint = plan.PromptFingerprint;

        proposals[0] = proposals[0] with { Arguments = "{\"changed\":true}" };

        Assert.Equal(fingerprint, plan.PromptFingerprint);
    }

    [Fact]
    public void AdmissionReservesPriceFromBothTokenLimits()
    {
        var engine = CreateEngine(_ => throw new InvalidOperationException("Admission must not resolve a provider."));
        var profile = ModelProfile.Live(ProviderKind.OpenAI, "fixture-model", LiveChatProfile.Text);
        var rates = new PriceQuote(10, 20, 0.02m, new DateOnly(2025, 1, 1));
        var settings = new RunConfiguration(ExecutionMode.Live, profile, new RunLimits(1024, 128, 30, rates));

        var plan = Assert.IsType<RunPlan>(engine.Prepare("model-adapter", settings).Plan);

        Assert.Equal(0.0128m, plan.ReservedUsd);
        var smallContext = settings with { Profile = ModelProfile.Live(ProviderKind.OpenAI, "fixture-model", LiveChatProfile.Text, contextWindowTokens: 128) };
        Assert.Equal(RunProblemCode.BudgetExceeded, engine.Prepare("model-adapter", smallContext).Problem?.Code);

        var rejected = settings with { Limits = settings.Limits with { Price = rates with { MaximumUsd = 0.001m } } };
        Assert.Equal(RunProblemCode.BudgetExceeded, engine.Prepare("model-adapter", rejected).Problem?.Code);
    }

    [Fact]
    public async Task APartialStreamIsNotSuccessful()
    {
        var provider = new FixedProvider([new ChatUpdate.Text("partial")]);
        var engine = CreateEngine(_ => provider);
        var plan = Assert.IsType<RunPlan>(engine.Prepare("streaming-responses", Offline()).Plan);

        var result = await engine.ExecuteAsync(plan, null, CancellationToken.None);

        Assert.Equal(RunStatus.Failed, result.Status);
        Assert.Equal(RunProblemCode.IncompleteStream, result.Problem?.Code);
        Assert.Equal("partial", result.Text);
        Assert.Equal(1, result.Metrics.AttemptedRequests);
        Assert.Equal(UsageSource.Unknown, result.Metrics.Usage.Source);
    }

    [Theory]
    [InlineData((ChatStopReason)99, UsageSource.Reported, 17)]
    [InlineData(ChatStopReason.Completed, (UsageSource)99, 17)]
    [InlineData(ChatStopReason.Completed, UsageSource.Reported, -1)]
    public async Task AnInvalidTerminalRecordCannotBecomeASuccessfulRun(ChatStopReason reason, UsageSource source, int inputTokens)
    {
        var response = new ChatResponse("fixture", new ChatTermination(reason, new TokenUsage(inputTokens, 4, source)));
        var engine = CreateEngine(_ => new WaitingProvider(response));
        var plan = Assert.IsType<RunPlan>(engine.Prepare("provider-abstraction", Offline()).Plan);

        var result = await engine.ExecuteAsync(plan, null, CancellationToken.None);

        Assert.Equal(RunStatus.Failed, result.Status);
        Assert.Equal(RunProblemCode.InvalidResponse, result.Problem?.Code);
        Assert.Equal(TokenUsage.Unknown, result.Metrics.Usage);
        Assert.Equal(1, result.Metrics.AttemptedRequests);
    }

    [Fact]
    public async Task InvalidStreamUsagePreservesThePartialTextAndFailsTheRun()
    {
        var provider = new FixedProvider([new ChatUpdate.Text("partial"),
            new ChatUpdate.Completed(new ChatTermination(ChatStopReason.Completed, new TokenUsage(17, -1, UsageSource.Reported)))]);
        var engine = CreateEngine(_ => provider);
        var plan = Assert.IsType<RunPlan>(engine.Prepare("streaming-responses", Offline()).Plan);

        var result = await engine.ExecuteAsync(plan, null, CancellationToken.None);

        Assert.Equal(RunStatus.Failed, result.Status);
        Assert.Equal(RunProblemCode.InvalidResponse, result.Problem?.Code);
        Assert.Equal("partial", result.Text);
        Assert.Equal(TokenUsage.Unknown, result.Metrics.Usage);
    }

    [Fact]
    public async Task LocalDeadlineCancelsTheProviderAndRecordsTimeout()
    {
        var clock = new ControlledTimeProvider();
        var provider = new WaitingProvider();
        var engine = CreateEngine(_ => provider, clock);
        var plan = Assert.IsType<RunPlan>(engine.Prepare("provider-abstraction", Offline()).Plan);

        var pending = engine.ExecuteAsync(plan, null, CancellationToken.None);
        clock.Expire();
        var outcome = await pending;

        Assert.Equal(RunStatus.TimedOut, outcome.Status);
        Assert.Equal(RunProblemCode.Timeout, outcome.Problem?.Code);
        Assert.Equal(1, outcome.Metrics.AttemptedRequests);
    }

    [Fact]
    public async Task CallerCancellationTakesPrecedenceAndPropagatesToTheProvider()
    {
        using var caller = new CancellationTokenSource();
        var clock = new ControlledTimeProvider();
        var provider = new WaitingProvider();
        var engine = CreateEngine(_ => provider, clock);
        var plan = Assert.IsType<RunPlan>(engine.Prepare("provider-abstraction", Offline()).Plan);

        var pending = engine.ExecuteAsync(plan, null, caller.Token);
        Assert.True(provider.Received.CanBeCanceled);
        caller.Cancel();
        clock.Expire();
        var outcome = await pending;

        Assert.True(provider.Received.IsCancellationRequested);
        Assert.Equal(RunStatus.Cancelled, outcome.Status);
        Assert.Equal(RunProblemCode.Cancelled, outcome.Problem?.Code);
    }

    [Fact]
    public async Task SecondStepSharesTheSameDeadlineAndLeavesUnknownAggregateUsage()
    {
        var clock = new ControlledTimeProvider();
        var first = new ChatResponse("ORD-1042", new ChatTermination(ChatStopReason.Completed, new TokenUsage(20, 4, UsageSource.Reported)));
        var provider = new WaitingProvider(first);
        var engine = CreateEngine(_ => provider, clock);
        var plan = Assert.IsType<RunPlan>(engine.Prepare("prompt-chaining", Offline()).Plan);

        var pending = engine.ExecuteAsync(plan, null, CancellationToken.None);
        Assert.Equal(2, provider.Calls);
        Assert.Equal(1, clock.TimersCreated);
        clock.Expire();
        var outcome = await pending;

        Assert.Equal(RunStatus.TimedOut, outcome.Status);
        Assert.Equal(2, outcome.Metrics.AttemptedRequests);
        Assert.Equal(TokenUsage.Unknown, outcome.Metrics.Usage);
        Assert.Equal(first.Termination.Usage, outcome.Steps[0].Usage);
        Assert.Equal(TokenUsage.Unknown, outcome.Steps[1].Usage);
    }

    [Fact]
    public async Task FollowUpThatWouldExceedTheInputBudgetIsNeverDispatched()
    {
        var first = new ChatResponse("shipping", new ChatTermination(ChatStopReason.Completed, TokenUsage.Unknown));
        var provider = new WaitingProvider(first);
        var engine = CreateEngine(_ => provider);
        var initial = Assert.IsType<RunPlan>(engine.Prepare("prompt-optimization", Offline()).Plan);
        var limits = RunLimits.Default with { MaxInputTokens = initial.EstimatedInputTokens };
        var settings = Offline() with { Limits = limits };
        var plan = Assert.IsType<RunPlan>(engine.Prepare("prompt-optimization", settings).Plan);

        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var outcome = await engine.ExecuteAsync(plan, null, deadline.Token);

        Assert.Equal(RunStatus.Failed, outcome.Status);
        Assert.Equal(RunProblemCode.BudgetExceeded, outcome.Problem?.Code);
        Assert.Equal(1, provider.Calls);
        Assert.Equal(1, outcome.Metrics.AttemptedRequests);
    }

    private static RunConfiguration Offline() => new(ExecutionMode.Offline, ModelProfile.Offline(), RunLimits.Default);

    private static PatternExecutionEngine CreateEngine(Func<ModelProfile, IChatProvider> createProvider, TimeProvider? clock = null) =>
        new(new PatternRegistry(PlannedCatalog.Load(), ApplicationScenarios.All), createProvider, clock ?? TimeProvider.System);

    private sealed class FixedProvider(IReadOnlyList<ChatUpdate> updates) : IChatProvider
    {
        public Task<ChatResponse> CompleteAsync(ChatRequest request, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("The selected pattern must stream.");

        public IAsyncEnumerable<ChatUpdate> StreamAsync(ChatRequest request, CancellationToken cancellationToken) =>
            updates.ToAsyncEnumerable();
    }

    private sealed class WaitingProvider(ChatResponse? first = null) : IChatProvider
    {
        private readonly TaskCompletionSource<ChatResponse> _pending = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public CancellationToken Received { get; private set; }

        public int Calls { get; private set; }

        public Task<ChatResponse> CompleteAsync(ChatRequest request, CancellationToken cancellationToken)
        {
            Calls++;
            Received = cancellationToken;
            return Calls == 1 && first is not null ? Task.FromResult(first) : _pending.Task.WaitAsync(cancellationToken);
        }

        public IAsyncEnumerable<ChatUpdate> StreamAsync(ChatRequest request, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("The selected pattern must use a buffered request.");
    }

    private sealed class ControlledTimeProvider : TimeProvider
    {
        private ControlledTimer? _timer;

        public int TimersCreated { get; private set; }

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            TimersCreated++;
            return _timer = new ControlledTimer(callback, state);
        }

        public void Expire() => _timer?.Fire();

        private sealed class ControlledTimer(TimerCallback callback, object? state) : ITimer
        {
            private bool _disposed;

            public bool Change(TimeSpan dueTime, TimeSpan period) => !_disposed;

            public void Dispose() => _disposed = true;

            public ValueTask DisposeAsync()
            {
                Dispose();
                return ValueTask.CompletedTask;
            }

            public void Fire()
            {
                if (!_disposed)
                {
                    callback(state);
                }
            }
        }
    }
}
