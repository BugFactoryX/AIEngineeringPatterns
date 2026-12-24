namespace AIEngineeringPatterns.Tests.ToolCalling;

public sealed class ToolPolicyTests
{
    private const string Name = "inventory_fixture";
    private const string East = """{"sku":"KIT-1042"}""";
    private const string West = """{"sku":"KIT-2084"}""";
    private static readonly JsonElement EmptySchema = JsonSerializer.SerializeToElement(new { type = "object" });
    private static readonly JsonElement ResultSchema = JsonSerializer.Deserialize<JsonElement>(
        """{"type":"object","properties":{"sku":{"type":"string"}},"required":["sku"],"additionalProperties":false}""");

    [Fact]
    public async Task IndependentReadsOverlapAndTheirObservationsKeepProposalOrder()
    {
        var bothStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseFirst = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseSecond = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var secondFinished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var started = 0;
        var tool = new CallbackTool(ToolEffect.ReadOnly, async (target, _, token) =>
        {
            if (Interlocked.Increment(ref started) == 2)
            {
                bothStarted.SetResult();
            }

            var first = target == "KIT-1042";
            await (first ? releaseFirst.Task : releaseSecond.Task).WaitAsync(token);
            if (!first)
            {
                secondFinished.SetResult();
            }

            return Completed(target);
        });
        var model = new ToolModel(Propose(new ToolCall("east", Name, East), new ToolCall("west", Name, West)), Answer());
        var (engine, plan) = Prepare(tool, model, new ToolLimits(2, 2, 2, 10), parallel: true);
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));

        var pending = engine.ExecuteAsync(plan, null, deadline.Token);
        await bothStarted.Task.WaitAsync(deadline.Token);
        Assert.False(pending.IsCompleted);
        releaseSecond.SetResult();
        await secondFinished.Task.WaitAsync(deadline.Token);
        releaseFirst.SetResult();
        var result = await pending;

        Assert.Equal(RunStatus.Succeeded, result.Status);
        Assert.Equal(new[] { "east", "west" }, result.Tools!.Events.Select(item => item.CallId));
        Assert.Equal(new[] { "east", "west" }, model.Requests[1].Messages.Where(message => message.Role == MessageRole.Tool)
            .Select(message => message.ToolCallId));
    }

    [Fact]
    public async Task ToolTimeoutCancelsTheOperationWithoutRetryingIt()
    {
        var received = CancellationToken.None;
        var tool = new CallbackTool(ToolEffect.ReadOnly, async (_, _, token) =>
        {
            received = token;
            await Task.Delay(Timeout.InfiniteTimeSpan, token);
            return Completed("unused");
        });
        var model = new ToolModel(Propose(new ToolCall("waiting", Name, East)));
        var (engine, plan) = Prepare(tool, model, new ToolLimits(1, 2, 1, 1, AttemptsPerCall: 2));

        var result = await engine.ExecuteAsync(plan, null, CancellationToken.None);

        Assert.True(received.IsCancellationRequested);
        Assert.Equal(RunStatus.Failed, result.Status);
        Assert.Equal(RunProblemCode.ToolTimedOut, result.Problem?.Code);
        var item = Assert.Single(result.Tools!.Events);
        Assert.Equal(ToolCallStatus.TimedOut, item.Status);
        Assert.Single(item.Attempts);
        Assert.Single(model.Requests);
    }

    [Fact]
    public async Task CallerCancellationAfterEffectDispatchRecordsAnUncertainOutcome()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var received = CancellationToken.None;
        var tool = new CallbackTool(ToolEffect.SimulatedWrite, async (_, _, token) =>
        {
            received = token;
            entered.SetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, token);
            return Completed("unused");
        });
        var model = new ToolModel(Propose(new ToolCall("write", Name, East)));
        var (engine, plan) = Prepare(tool, model, new ToolLimits(1, 2, 1, 10, AttemptsPerCall: 2));
        using var caller = new CancellationTokenSource(TimeSpan.FromSeconds(5));

        var pending = engine.ExecuteAsync(plan, null, caller.Token, Approve);
        await entered.Task.WaitAsync(caller.Token);
        caller.Cancel();
        var result = await pending;

        Assert.True(received.IsCancellationRequested);
        Assert.Equal(RunStatus.Cancelled, result.Status);
        var item = Assert.Single(result.Tools!.Events);
        Assert.Equal(ToolCallStatus.Cancelled, item.Status);
        Assert.Equal(ToolApprovalStatus.Approved, item.Approval);
        Assert.True(item.EffectUncertain);
        Assert.Single(item.Attempts);
    }

    [Fact]
    public async Task CallerCancellationWhileAwaitingApprovalPreventsDispatch()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var tool = new CallbackTool(ToolEffect.SimulatedWrite, (_, _, _) => throw new InvalidOperationException("The tool should not be dispatched."));
        var model = new ToolModel(Propose(new ToolCall("write", Name, East)));
        var (engine, plan) = Prepare(tool, model, new ToolLimits(1, 1, 1, 10));
        using var caller = new CancellationTokenSource(TimeSpan.FromSeconds(5));

        var pending = engine.ExecuteAsync(plan, null, caller.Token, async (request, token) =>
        {
            entered.SetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, token);
            return new ToolApprovalDecision(request.Ticket, true);
        });
        await entered.Task.WaitAsync(caller.Token);
        caller.Cancel();
        var result = await pending;

        Assert.Equal(RunStatus.Cancelled, result.Status);
        var item = Assert.Single(result.Tools!.Events);
        Assert.Empty(item.Attempts);
        Assert.False(item.EffectUncertain);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CancellationWaitsForOwnedCallbackCleanup(bool duringApproval)
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var cleaningUp = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseCleanup = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var tool = new CallbackTool(ToolEffect.SimulatedWrite, async (_, _, token) =>
        {
            await HoldUntilCancelledAsync(token);
            return Completed("unused");
        });
        var model = new ToolModel(Propose(new ToolCall("cleanup", Name, East)));
        var (engine, plan) = Prepare(tool, model, new ToolLimits(1, 1, 1, 10));
        using var caller = new CancellationTokenSource();
        using var watchdog = new CancellationTokenSource(TimeSpan.FromSeconds(5));

        var pending = engine.ExecuteAsync(plan, null, caller.Token, async (request, token) =>
        {
            if (duringApproval)
            {
                await HoldUntilCancelledAsync(token);
            }

            return new ToolApprovalDecision(request.Ticket, true);
        });
        try
        {
            await entered.Task.WaitAsync(watchdog.Token);
            caller.Cancel();
            await cleaningUp.Task.WaitAsync(watchdog.Token);
            await Assert.ThrowsAsync<TimeoutException>(() => pending.WaitAsync(TimeSpan.FromMilliseconds(150), watchdog.Token));
        }
        finally
        {
            releaseCleanup.TrySetResult();
        }

        var result = await pending.WaitAsync(watchdog.Token);
        Assert.Equal(RunStatus.Cancelled, result.Status);
        Assert.Equal(duringApproval ? 0 : 1, result.Tools?.AttemptedExecutions);

        async Task HoldUntilCancelledAsync(CancellationToken token)
        {
            entered.SetResult();
            try
            {
                await Task.Delay(Timeout.InfiniteTimeSpan, token);
            }
            finally
            {
                cleaningUp.SetResult();
                await releaseCleanup.Task;
            }
        }
    }

    [Fact]
    public async Task AnEffectIsNeverAutomaticallyRetriedAfterATransientOutcome()
    {
        var invocations = new List<ToolInvocation>();
        var tool = new CallbackTool(ToolEffect.SimulatedWrite, (_, invocation, _) =>
        {
            invocations.Add(invocation);
            return ValueTask.FromResult(new ToolResponse(ToolOutcome.TransientFailure));
        });
        var model = new ToolModel(Propose(new ToolCall("write", Name, East)));
        var (engine, plan) = Prepare(tool, model, new ToolLimits(1, 2, 1, 10, AttemptsPerCall: 2));

        var result = await engine.ExecuteAsync(plan, null, CancellationToken.None, Approve);

        Assert.Equal(RunStatus.Failed, result.Status);
        var item = Assert.Single(result.Tools!.Events);
        Assert.True(item.EffectUncertain);
        var invocation = Assert.Single(invocations);
        Assert.Equal(item.OperationId, invocation.OperationId);
        Assert.Equal(1, invocation.Attempt);
    }

    [Fact]
    public async Task APolicyCodeReturnedAfterDispatchCannotBePresentedAsARejectedProposal()
    {
        var tool = new CallbackTool(ToolEffect.SimulatedWrite, (_, _, _) => ValueTask.FromResult(new ToolResponse(ToolOutcome.Failed,
            Problem: new RunProblem(RunProblemCode.ToolApprovalDenied, "The fixture failed after dispatch."))));
        var model = new ToolModel(Propose(new ToolCall("write", Name, East)), Answer());
        var (engine, plan) = Prepare(tool, model, new ToolLimits(1, 1, 1, 10), expectedRejection: RunProblemCode.ToolApprovalDenied);

        var result = await engine.ExecuteAsync(plan, null, CancellationToken.None, Approve);

        Assert.Equal(RunStatus.Failed, result.Status);
        Assert.Equal(RunProblemCode.ToolApprovalDenied, result.Problem?.Code);
        var item = Assert.Single(result.Tools!.Events);
        Assert.Single(item.Attempts);
        Assert.True(item.EffectUncertain);
        Assert.Single(model.Requests);
    }

    [Fact]
    public async Task RepeatedEffectReusesTheSettledOperationWithoutAnotherApprovalOrDispatch()
    {
        var approvals = new List<ToolApprovalTicket>();
        var effects = new List<ToolInvocation>();
        var tool = new CallbackTool(ToolEffect.SimulatedWrite, (target, invocation, _) =>
        {
            effects.Add(invocation);
            return ValueTask.FromResult(Completed(target));
        });
        var model = new ToolModel(Propose(new ToolCall("first", Name, East)), Propose(new ToolCall("repeat", Name, East)), Answer());
        var (engine, plan) = Prepare(tool, model, new ToolLimits(2, 2, 1, 10), rounds: 2);

        var result = await engine.ExecuteAsync(plan, null, CancellationToken.None, (request, token) =>
        {
            approvals.Add(request.Ticket);
            return Approve(request, token);
        });

        Assert.Equal(RunStatus.Succeeded, result.Status);
        var effect = Assert.Single(effects);
        var approval = Assert.Single(approvals);
        Assert.Equal(result.RunId, approval.RunId);
        Assert.Equal(effect.RunId, approval.RunId);
        Assert.Equal(effect.OperationId, approval.OperationId);
        Assert.Equal(new[] { ToolCallStatus.Succeeded, ToolCallStatus.Deduplicated }, result.Tools!.Events.Select(item => item.Status));
        Assert.All(result.Tools.Events, item => Assert.Equal(effect.OperationId, item.OperationId));
    }

    [Fact]
    public async Task ParallelBatchesDoNotEnterEffectHandlersOrAskForApproval()
    {
        var requests = 0;
        var tool = new CallbackTool(ToolEffect.SimulatedWrite, (_, _, _) => throw new InvalidOperationException("Effects must not run in parallel."));
        var model = new ToolModel(Propose(new ToolCall("east", Name, East), new ToolCall("west", Name, West)));
        var (engine, plan) = Prepare(tool, model, new ToolLimits(2, 2, 2, 10), parallel: true);

        var result = await engine.ExecuteAsync(plan, null, CancellationToken.None, (request, token) =>
        {
            requests++;
            return Approve(request, token);
        });

        Assert.Equal(RunProblemCode.ToolNotAllowed, result.Problem?.Code);
        Assert.Equal(0, result.Tools?.AttemptedExecutions);
        Assert.Equal(0, requests);
    }

    [Theory]
    [InlineData("""{"sku":42}""")]
    [InlineData("""{"sku":"KIT-2084","sku":"KIT-1042"}""")]
    [InlineData("""{"sku":"\uD800"}""")]
    public async Task InvalidToolResultsDoNotEnterTheModelConversation(string json)
    {
        using var document = JsonDocument.Parse(json);
        var tool = new CallbackTool(ToolEffect.ReadOnly, (_, _, _) =>
            ValueTask.FromResult(new ToolResponse(ToolOutcome.Succeeded, new ToolOutput(document.RootElement))));
        var model = new ToolModel(Propose(new ToolCall("malformed", Name, East)));
        var (engine, plan) = Prepare(tool, model, new ToolLimits(1, 1, 1, 10));

        var result = await engine.ExecuteAsync(plan, null, CancellationToken.None);

        Assert.Equal(RunProblemCode.InvalidToolResult, result.Problem?.Code);
        Assert.Single(model.Requests);
        Assert.Null(Assert.Single(result.Tools!.Events).Result);
    }

    [Fact]
    public void RegistryRejectsDuplicateNamesAndFiltersDiscoveryByScope()
    {
        var tool = new CallbackTool(ToolEffect.ReadOnly, (_, _, _) => throw new InvalidOperationException("Discovery is read-only."));
        Assert.Throws<ArgumentException>(() => new ToolRegistry([tool, tool]));

        var registry = new ToolRegistry([tool]);
        Assert.Empty(registry.Discover(ToolPermission.None).Functions);
        Assert.Empty(registry.Discover(ToolPermission.ReservationSimulation).Functions);
        Assert.Equal(Name, Assert.Single(registry.Discover(ToolPermission.CatalogRead).Functions).Name);
        Assert.Same(tool, registry.Find(Name));
    }

    [Fact]
    public void ToolOfferOwnsItsSchemasAndRejectsDuplicateDefinitions()
    {
        ToolOffer offer;
        using (var document = JsonDocument.Parse("""{"type":"object"}"""))
        {
            offer = new ToolOffer([new ToolSignature(Name, "Read the fixture.", document.RootElement)]);
        }

        var signature = Assert.Single(offer.Functions);
        Assert.Equal("object", signature.InputSchema.GetProperty("type").GetString());
        Assert.Throws<ArgumentException>(() => new ToolOffer([signature, signature]));
    }

    private static (PatternExecutionEngine Engine, RunPlan Plan) Prepare(ITool tool, ToolModel model, ToolLimits limits,
        bool parallel = false, int rounds = 1, RunProblemCode? expectedRejection = null)
    {
        const string id = "tool-fixture";
        var category = new PatternCategory("fixtures", "Fixtures");
        var catalog = new PatternCatalog([category], [new PatternDescriptor(id, "Tool fixture", [category.Id], PatternStatus.Available)]);
        var tools = new ToolRegistry([tool]);
        var scope = tool.Definition.Permission;
        var round = new ToolRound("choose", tools.Discover(scope, parallel), scope, ["KIT-1042", "KIT-2084"]);
        var workflow = new ToolWorkflow(() => tools, Enumerable.Repeat(round, rounds).ToArray(), limits, expectedRejection);
        var scenario = new PatternScenario(id, "Exercise the dispatch policy.", ChatOperation.ToolCalling,
            [new ChatMessage(MessageRole.User, "Read the fixture.")], ToolWorkflow: workflow);
        var engine = new PatternExecutionEngine(new PatternRegistry(catalog, [scenario]), _ => model, TimeProvider.System);
        var configuration = new RunConfiguration(ExecutionMode.Offline, ModelProfile.Offline(), RunLimits.Default);
        return (engine, Assert.IsType<RunPlan>(engine.Prepare(id, configuration).Plan));
    }

    private static ToolResponse Completed(string sku) =>
        new(ToolOutcome.Succeeded, new ToolOutput(JsonSerializer.SerializeToElement(new { sku })));

    private static ChatResponse Propose(params ToolCall[] calls) => new("", new ChatTermination(ChatStopReason.ToolCalls, TokenUsage.Unknown), calls);

    private static ChatResponse Answer() => new("Result received.", new ChatTermination(ChatStopReason.Completed, TokenUsage.Unknown));

    private static ValueTask<ToolApprovalDecision> Approve(ToolApprovalRequest request, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        return ValueTask.FromResult(new ToolApprovalDecision(request.Ticket, true));
    }

    private sealed class CallbackTool(ToolEffect effect,
        Func<string, ToolInvocation, CancellationToken, ValueTask<ToolResponse>> execute) : ITool
    {
        private static readonly JsonSchema OutputValidator = JsonSchema.FromText(ResultSchema.GetRawText());

        public ToolDefinition Definition { get; } = new(Name, "Synthetic inventory state.", EmptySchema, ResultSchema,
            effect == ToolEffect.ReadOnly ? ToolPermission.CatalogRead : ToolPermission.ReservationSimulation, effect);

        public bool ValidateOutput(JsonElement output) => OutputValidator.Evaluate(output).IsValid;

        public ToolBinding Bind(JsonElement arguments)
        {
            var target = arguments.GetProperty("sku").GetString() ?? throw new JsonException("Missing target.");
            return new ToolBinding(target, JsonSerializer.SerializeToElement(new { sku = target }),
                (invocation, token) => execute(target, invocation, token));
        }
    }

    private sealed class ToolModel(params ChatResponse[] responses) : IChatProvider
    {
        public List<ChatRequest> Requests { get; } = [];

        public Task<ChatResponse> CompleteAsync(ChatRequest request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            return Task.FromResult(responses[Requests.Count - 1]);
        }

        public IAsyncEnumerable<ChatUpdate> StreamAsync(ChatRequest request, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("The model must use tool requests.");
    }
}
