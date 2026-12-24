namespace AIEngineeringPatterns.Tests.ToolCalling;

public sealed class ToolPatternTests
{
    private const string Lookup = "lookup_product";
    private const string Starter = """{"sku":"KIT-1042"}""";
    private const string Related = """{"sku":"KIT-2084"}""";

    [Theory]
    [InlineData("basic-tool-calling", "KIT-1042 has 12", 1, 1, 1, 2)]
    [InlineData("sequential-tool-calling", "accessory kit has 7", 2, 2, 2, 3)]
    [InlineData("parallel-tool-calling", "KIT-2084 has 7", 2, 2, 1, 2)]
    [InlineData("conditional-tool-selection", "KIT-1042 has 12", 1, 1, 1, 2)]
    [InlineData("tool-registry", "KIT-1042 is the starter kit", 1, 1, 1, 2)]
    [InlineData("tool-argument-validation", "arguments failed validation", 1, 0, 1, 2)]
    [InlineData("tool-result-processing", "12 sellable units", 1, 1, 1, 2)]
    [InlineData("dynamic-tool-discovery", "KIT-1042 has 12", 1, 1, 1, 2)]
    [InlineData("tool-execution-authorization", "outside this run's scope", 1, 0, 1, 2)]
    [InlineData("tool-retry-and-error-handling", "KIT-1042 has 12", 1, 2, 1, 2)]
    [InlineData("tool-call-deduplication", "KIT-1042 has 12", 2, 1, 1, 2)]
    [InlineData("human-approval-before-tool-execution", "No reservation was made", 1, 0, 1, 2)]
    public async Task AvailableToolPatternsExposeTheirDeterministicOutcomes(
        string id, string answer, int calls, int executions, int iterations, int modelRequests)
    {
        var engine = CreateEngine(profile => new DeterministicMockProvider(profile));

        var result = await ExecuteAsync(engine, id);

        Assert.Equal(RunStatus.Succeeded, result.Status);
        Assert.Contains(answer, result.Text, StringComparison.Ordinal);
        Assert.Equal(UsageSource.Simulated, result.Metrics.Usage.Source);
        Assert.Equal(modelRequests, result.Metrics.AttemptedRequests);
        var tools = Assert.IsType<ToolRunSummary>(result.Tools);
        Assert.Equal(calls, tools.Calls);
        Assert.Equal(executions, tools.AttemptedExecutions);
        Assert.Equal(iterations, tools.Iterations);
        Assert.Equal(calls, tools.Events.Count);
        Assert.All(tools.Events, item => Assert.True(item.ElapsedMilliseconds >= 0));
    }

    [Theory]
    [InlineData("basic-tool-calling", 17)]
    [InlineData("parallel-tool-calling", 35)]
    public async Task AFixtureToolProposalThatExceedsTheOutputLimitIsTruncatedWithoutDispatch(string id, int limit)
    {
        var engine = CreateEngine(profile => new DeterministicMockProvider(profile));
        var configuration = new RunConfiguration(ExecutionMode.Offline, ModelProfile.Offline(), RunLimits.Default with { MaxOutputTokens = limit });
        var plan = Assert.IsType<RunPlan>(engine.Prepare(id, configuration).Plan);

        var result = await engine.ExecuteAsync(plan, null, CancellationToken.None);

        Assert.Equal(RunStatus.Truncated, result.Status);
        Assert.Equal(RunProblemCode.Truncated, result.Problem?.Code);
        Assert.Equal(0, result.Tools?.AttemptedExecutions);
        Assert.Equal(limit, result.Metrics.Usage.OutputTokens);
        Assert.Equal(UsageSource.Simulated, result.Metrics.Usage.Source);
    }

    [Fact]
    public async Task SequentialRoundTakesItsAuthorizedTargetFromThePreviousResult()
    {
        var model = new ToolModel(Propose(new ToolCall("first", Lookup, Starter)),
            Propose(new ToolCall("second", Lookup, Related)), Complete("Both products were found."));

        var result = await ExecuteAsync(CreateEngine(_ => model), "sequential-tool-calling");

        Assert.Equal(RunStatus.Succeeded, result.Status);
        Assert.Equal(3, model.Requests.Count);
        var history = model.Requests[1].Messages;
        Assert.Equal(MessageRole.Assistant, history[^2].Role);
        Assert.Equal("first", Assert.Single(history[^2].ToolCalls!).Id);
        Assert.Equal(MessageRole.Tool, history[^1].Role);
        Assert.Equal("first", history[^1].ToolCallId);
        using var observation = JsonDocument.Parse(history[^1].Text);
        var first = observation.RootElement.GetProperty("result");
        Assert.Equal("KIT-2084", first.GetProperty("relatedSku").GetString());
        Assert.Equal(12, first.GetProperty("sellable").GetInt32());
        Assert.Null(model.Requests[2].Tools);
        Assert.Equal(new[] { "KIT-1042", "KIT-2084" }, result.Tools!.Events.Select(item => item.Arguments!.Value.GetProperty("sku").GetString()));
    }

    [Fact]
    public async Task SequentialRoundCannotLookUpAnUnrelatedProduct()
    {
        var model = new ToolModel(Propose(new ToolCall("first", Lookup, Starter)), Propose(new ToolCall("second", Lookup, Starter)));

        var result = await ExecuteAsync(CreateEngine(_ => model), "sequential-tool-calling");

        Assert.Equal(RunStatus.Failed, result.Status);
        Assert.Equal(RunProblemCode.ToolNotAllowed, result.Problem?.Code);
        Assert.Equal(1, result.Tools?.AttemptedExecutions);
        Assert.Equal(2, model.Requests.Count);
    }

    [Fact]
    public async Task ConditionalModelMayAnswerWithoutCallingATool()
    {
        var model = new ToolModel(Complete("This question can be answered from the definition of stock."));

        var result = await ExecuteAsync(CreateEngine(_ => model), "conditional-tool-selection");

        Assert.Equal(RunStatus.Succeeded, result.Status);
        Assert.Equal(0, result.Tools?.Calls);
        Assert.Equal(0, result.Tools?.AttemptedExecutions);
        Assert.Single(model.Requests);
    }

    [Fact]
    public async Task DynamicDiscoveryOffersOnlyReadToolsFromTheRunRegistry()
    {
        var model = new ToolModel(Propose(new ToolCall("catalog", Lookup, Starter)), Complete("Catalog result received."));

        var result = await ExecuteAsync(CreateEngine(_ => model), "dynamic-tool-discovery");

        Assert.Equal(RunStatus.Succeeded, result.Status);
        var offer = Assert.IsType<ToolOffer>(model.Requests[0].Tools);
        var function = Assert.Single(offer.Functions);
        Assert.Equal(Lookup, function.Name);
        Assert.Equal("sku", function.InputSchema.GetProperty("required")[0].GetString());
        Assert.Null(model.Requests[1].Tools);
    }

    [Theory]
    [InlineData("{", RunProblemCode.InvalidToolArguments)]
    [InlineData("{}", RunProblemCode.InvalidToolArguments)]
    [InlineData("""{"sku":27}""", RunProblemCode.InvalidToolArguments)]
    [InlineData("""{"sku":"KIT-1042","unexpected":true}""", RunProblemCode.InvalidToolArguments)]
    [InlineData("""{"sku":"KIT-2084","sku":"KIT-1042"}""", RunProblemCode.InvalidToolArguments)]
    [InlineData("""{"sku":"\uD800"}""", RunProblemCode.InvalidToolArguments)]
    [InlineData(Related, RunProblemCode.ToolNotAllowed)]
    public async Task InvalidOrUnassociatedArgumentsAreRejectedBeforeDispatch(string arguments, RunProblemCode code)
    {
        var model = new ToolModel(Propose(new ToolCall("candidate", Lookup, arguments)));

        var result = await ExecuteAsync(CreateEngine(_ => model), "basic-tool-calling");

        Assert.Equal(RunStatus.Failed, result.Status);
        Assert.Equal(code, result.Problem?.Code);
        var tool = Assert.Single(result.Tools!.Events);
        Assert.Equal(ToolCallStatus.Rejected, tool.Status);
        Assert.Empty(tool.Attempts);
        Assert.Null(tool.Result);
        Assert.Single(model.Requests);
    }

    [Theory]
    [InlineData("""{"sku":"KIT-2084","sku":"KIT-1042"}""")]
    [InlineData("""{"sku":"\uD800"}""")]
    public void TheRegisteredInventoryBindingRejectsAmbiguousOrUnreadableJson(string arguments)
    {
        using var document = JsonDocument.Parse(arguments);
        var lookup = SyntheticInventory.CreateLookup();

        Assert.Null(lookup.Bind(document.RootElement));
    }

    [Fact]
    public async Task ParallelBatchWithAnUnofferedToolDispatchesNeitherProposal()
    {
        var model = new ToolModel(Propose(new ToolCall("read", Lookup, Starter), new ToolCall("other", "simulate_reservation", Starter)));

        var result = await ExecuteAsync(CreateEngine(_ => model), "parallel-tool-calling");

        Assert.Equal(RunProblemCode.ToolNotAllowed, result.Problem?.Code);
        Assert.Equal(0, result.Tools?.AttemptedExecutions);
        Assert.Equal(new[] { "read", "other" }, result.Tools!.Events.Select(item => item.CallId));
        Assert.All(result.Tools.Events, item => Assert.Empty(item.Attempts));
    }

    [Fact]
    public async Task ReusedProtocolCallIdsAreRejectedInsteadOfTreatedAsDuplicateOperations()
    {
        var model = new ToolModel(Propose(new ToolCall("same", Lookup, Starter), new ToolCall("same", Lookup, Related)));

        var result = await ExecuteAsync(CreateEngine(_ => model), "parallel-tool-calling");

        Assert.Equal(RunProblemCode.InvalidToolCall, result.Problem?.Code);
        Assert.Equal(0, result.Tools?.AttemptedExecutions);
    }

    [Fact]
    public async Task ProposedBatchCannotExceedTheScenarioCallBudget()
    {
        var model = new ToolModel(Propose(new ToolCall("first", Lookup, Starter), new ToolCall("second", Lookup, Related)));

        var result = await ExecuteAsync(CreateEngine(_ => model), "basic-tool-calling");

        Assert.Equal(RunProblemCode.BudgetExceeded, result.Problem?.Code);
        Assert.Equal(0, result.Tools?.AttemptedExecutions);
        Assert.Equal(2, result.Tools?.Calls);
    }

    [Fact]
    public async Task DeduplicationRetainsSeparateCallIdsAndOneCanonicalOperation()
    {
        var engine = CreateEngine(profile => new DeterministicMockProvider(profile));

        var result = await ExecuteAsync(engine, "tool-call-deduplication");

        var tools = Assert.IsType<ToolRunSummary>(result.Tools);
        var first = tools.Events[0];
        var second = tools.Events[1];
        Assert.Equal(ToolCallStatus.Succeeded, first.Status);
        Assert.Equal(ToolCallStatus.Deduplicated, second.Status);
        Assert.NotEqual(first.CallId, second.CallId);
        Assert.Equal(first.OperationId, second.OperationId);
        Assert.True(JsonElement.DeepEquals(first.Result!.Value, second.Result!.Value));
        Assert.Single(first.Attempts);
        Assert.Empty(second.Attempts);
    }

    [Fact]
    public async Task TransientReadRetryRecordsTheAttemptOutcomesAndOneOperation()
    {
        var engine = CreateEngine(profile => new DeterministicMockProvider(profile));

        var result = await ExecuteAsync(engine, "tool-retry-and-error-handling");

        var tool = Assert.Single(result.Tools!.Events);
        Assert.Equal(ToolCallStatus.Succeeded, tool.Status);
        Assert.Equal(new[] { 1, 2 }, tool.Attempts.Select(attempt => attempt.Number));
        Assert.Equal(new[] { ToolCallStatus.Failed, ToolCallStatus.Succeeded }, tool.Attempts.Select(attempt => attempt.Status));
    }

    [Theory]
    [InlineData("matching", true)]
    [InlineData("denied", false)]
    [InlineData("other-run", false)]
    [InlineData("changed-target", false)]
    [InlineData("changed-arguments", false)]
    [InlineData("expired", false)]
    [InlineData("missing", false)]
    public async Task ApprovalMustMatchTheCurrentRunToolAndArguments(string decision, bool executes)
    {
        var clock = new ApprovalClock();
        var engine = CreateEngine(profile => new DeterministicMockProvider(profile), clock);

        var result = await ExecuteAsync(engine, "human-approval-before-tool-execution", (request, _) =>
        {
            var ticket = request.Ticket;
            Assert.Equal("simulate_reservation", ticket.Tool);
            Assert.Equal("KIT-1042", ticket.Target);
            Assert.Equal("KIT-1042", request.Arguments.GetProperty("sku").GetString());
            if (decision == "missing")
            {
                return ValueTask.FromResult<ToolApprovalDecision>(null!);
            }

            if (decision == "expired")
            {
                clock.Now = ticket.ExpiresAt.AddSeconds(1);
            }

            var returned = decision switch
            {
                "other-run" => ticket with { RunId = Guid.NewGuid() },
                "changed-target" => ticket with { Target = "KIT-2084" },
                "changed-arguments" => ticket with { ArgumentFingerprint = "unrelated" },
                _ => ticket
            };
            return ValueTask.FromResult(new ToolApprovalDecision(returned, decision != "denied"));
        });

        Assert.Equal(RunStatus.Succeeded, result.Status);
        var tool = Assert.Single(result.Tools!.Events);
        Assert.Equal(executes ? 1 : 0, tool.Attempts.Count);
        Assert.Equal(executes ? ToolApprovalStatus.Approved : ToolApprovalStatus.Denied, tool.Approval);
        if (executes)
        {
            Assert.Equal("SIM-KIT-1042", tool.Result!.Value.GetProperty("reference").GetString());
            Assert.Contains("approved simulation", result.Text, StringComparison.Ordinal);
        }
        else
        {
            Assert.Equal(RunProblemCode.ToolApprovalDenied, tool.Problem?.Code);
            Assert.Null(tool.Result);
        }
    }

    [Theory]
    [InlineData(ChatStopReason.Completed, true, RunProblemCode.InvalidToolCall)]
    [InlineData(ChatStopReason.ToolCalls, false, RunProblemCode.InvalidToolCall)]
    [InlineData(ChatStopReason.Completed, false, RunProblemCode.ToolCallRequired)]
    [InlineData(ChatStopReason.Truncated, true, RunProblemCode.Truncated)]
    [InlineData(ChatStopReason.Refused, true, RunProblemCode.Refused)]
    public async Task InvalidOrInterruptedModelOutcomesNeverDispatchTools(ChatStopReason reason, bool hasCalls, RunProblemCode code)
    {
        var model = new ToolModel(new ChatResponse("fixture", new ChatTermination(reason, TokenUsage.Unknown),
            hasCalls ? [new ToolCall("candidate", Lookup, Starter)] : []));

        var result = await ExecuteAsync(CreateEngine(_ => model), "basic-tool-calling");

        Assert.Equal(code, result.Problem?.Code);
        Assert.Equal(0, result.Tools?.AttemptedExecutions);
        Assert.Single(model.Requests);
    }

    [Fact]
    public async Task FinalModelTurnCannotProposeAnotherTool()
    {
        var model = new ToolModel(Propose(new ToolCall("first", Lookup, Starter)), Propose(new ToolCall("late", Lookup, Starter)));

        var result = await ExecuteAsync(CreateEngine(_ => model), "basic-tool-calling");

        Assert.Equal(RunProblemCode.UnexpectedToolCall, result.Problem?.Code);
        Assert.Equal(1, result.Tools?.AttemptedExecutions);
        Assert.Null(model.Requests[1].Tools);
    }

    [Fact]
    public void LivePreflightRequiresToolCapabilityAndEnoughModelRequests()
    {
        var engine = CreateEngine(_ => throw new InvalidOperationException("Admission must not resolve the provider."));
        var text = ModelProfile.Live(ProviderKind.Ollama, "fixture", LiveChatProfile.Text);
        var capable = ModelProfile.Live(ProviderKind.Ollama, "fixture", LiveChatProfile.Tools);
        var limits = RunLimits.Default with { MaxRequests = 2 };
        var settings = new RunConfiguration(ExecutionMode.Live, text, limits);

        Assert.Equal(RunProblemCode.UnknownCapability, engine.Prepare("basic-tool-calling", settings).Problem?.Code);
        settings = settings with { Profile = capable };
        Assert.Equal(RunProblemCode.BudgetExceeded, engine.Prepare("sequential-tool-calling", settings).Problem?.Code);
        var plan = Assert.IsType<RunPlan>(engine.Prepare("sequential-tool-calling", settings with { Limits = RunLimits.Default }).Plan);
        Assert.Equal(3, plan.MaxRequests);
        Assert.Equal(2, plan.ToolIterations);
        Assert.Equal(Lookup, Assert.Single(plan.OfferedTools));
    }

    private static PatternExecutionEngine CreateEngine(Func<ModelProfile, IChatProvider> provider, TimeProvider? clock = null) =>
        new(new PatternRegistry(PlannedCatalog.Load(), ApplicationScenarios.All), provider, clock ?? TimeProvider.System);

    private static async Task<RunResult> ExecuteAsync(PatternExecutionEngine engine, string id, ToolApprover? approver = null)
    {
        var plan = Assert.IsType<RunPlan>(engine.Prepare(id, new RunConfiguration(ExecutionMode.Offline, ModelProfile.Offline(), RunLimits.Default)).Plan);
        return await engine.ExecuteAsync(plan, null, CancellationToken.None, approver);
    }

    private static ChatResponse Propose(params ToolCall[] calls) => new("", new ChatTermination(ChatStopReason.ToolCalls, TokenUsage.Unknown), calls);

    private static ChatResponse Complete(string text) => new(text, new ChatTermination(ChatStopReason.Completed, TokenUsage.Unknown));

    private sealed class ToolModel(params ChatResponse[] responses) : IChatProvider
    {
        public List<ChatRequest> Requests { get; } = [];

        public Task<ChatResponse> CompleteAsync(ChatRequest request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            return Task.FromResult(responses[Requests.Count - 1]);
        }

        public IAsyncEnumerable<ChatUpdate> StreamAsync(ChatRequest request, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Tool workflows use buffered model requests.");
    }

    private sealed class ApprovalClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = DateTimeOffset.UtcNow;

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
