namespace AIEngineeringPatterns.Core.Runtime;

public sealed class PatternExecutionEngine(PatternRegistry registry, Func<ModelProfile, IChatProvider> createProvider, TimeProvider timeProvider)
{
    private const int MaxResponseCharacters = 65_536;

    public PatternRegistry Registry { get; } = registry;

    public RunAdmission Prepare(string id, RunConfiguration configuration)
    {
        var pattern = Registry.Catalog.FindPattern(id);
        if (pattern is null)
        {
            return Reject(RunProblemCode.PatternNotFound, "Unknown pattern ID.");
        }

        var scenario = Registry.FindScenario(pattern);
        if (scenario is null)
        {
            return Reject(RunProblemCode.PatternPlanned, "This pattern is Planned and has no runnable demonstration.");
        }

        var model = configuration.Profile;
        var limits = configuration.Limits;
        var expectedMode = model.Provider == ProviderKind.Mock ? ExecutionMode.Offline : ExecutionMode.Live;
        if (configuration.Mode != expectedMode || !limits.IsValid)
        {
            return Reject(RunProblemCode.InvalidConfiguration, "Check the execution mode and the request, input, output, timeout, and pricing limits.");
        }

        if (scenario.OfflineOnly && configuration.Mode != ExecutionMode.Offline)
        {
            return Reject(RunProblemCode.InvalidConfiguration, "This demonstration uses the offline fixture profile.");
        }

        if (configuration.Question is { } question &&
            (scenario.PrepareInput is null || string.IsNullOrWhiteSpace(question) ||
                question.Length > RunConfiguration.MaximumQuestionLength || question.Any(char.IsControl)))
        {
            return Reject(RunProblemCode.InvalidConfiguration,
                $"Custom questions require a retrieval lesson and up to {RunConfiguration.MaximumQuestionLength} printable characters.");
        }

        if (configuration.ShowSources && scenario.PrepareInput is null)
        {
            return Reject(RunProblemCode.InvalidConfiguration, "Showing source documents requires a retrieval lesson.");
        }

        if (configuration.Memory is { } memory &&
            (scenario.ContextMemory is null || !Enum.IsDefined(memory.Action) ||
                (memory.Action == MemoryAction.Demonstrate && memory.SessionId is not null) ||
                (memory.Action != MemoryAction.Demonstrate && !scenario.ContextMemory.SupportsSessionActions) ||
                (memory.SessionId is not null && !MemorySelection.IsValidSessionId(memory.SessionId))))
        {
            return Reject(RunProblemCode.InvalidConfiguration, "Choose an eligible memory lesson, action, and a simple lowercase session ID.");
        }

        McpTarget? mcp = null;
        if (scenario.Mcp is { } mcpScenario)
        {
            if (configuration.Mode != ExecutionMode.Offline)
            {
                return Reject(RunProblemCode.InvalidConfiguration, "MCP demonstrations require the offline local profile.");
            }

            var defaults = mcpScenario.DefaultTarget;
            mcp = new McpTarget(configuration.Mcp?.Peer ?? defaults.Peer,
                configuration.Mcp?.Transport ?? defaults.Transport, configuration.Mcp?.Revision ?? defaults.Revision);
            if (!Enum.IsDefined(mcp.Peer) || !Enum.IsDefined(mcp.Transport) || !Enum.IsDefined(mcp.Revision) ||
                (mcpScenario.RequiredTransport is { } requiredTransport && mcp.Transport != requiredTransport) ||
                (mcpScenario.RequiredPeer is { } requiredPeer && mcp.Peer != requiredPeer))
            {
                return Reject(RunProblemCode.InvalidConfiguration, "The selected server or transport is outside this demonstration's local profile.");
            }
        }
        else if (configuration.Mcp is not null)
        {
            return Reject(RunProblemCode.InvalidConfiguration, "Server and transport options require an MCP demonstration.");
        }

        if (scenario.Operation == ChatOperation.LocalMcp)
        {
            return new RunAdmission(new RunPlan(scenario, configuration, 0, null, mcp), null);
        }

        var maxRequests = scenario.RequestLimit(configuration);
        if (maxRequests > limits.MaxRequests)
        {
            return Reject(RunProblemCode.BudgetExceeded, $"This demonstration requires a budget of {maxRequests} model requests.");
        }

        var inputEstimate = 0;
        var problem = maxRequests == 0 ? null : CheckPrompt(scenario.InitialPrompt, scenario.Operation, configuration, out inputEstimate);
        if (problem is not null)
        {
            return new RunAdmission(null, problem);
        }

        var price = limits.Price;
        if (expectedMode == ExecutionMode.Live && model.Endpoint?.IsLoopback == false && price is null)
        {
            return Reject(RunProblemCode.InvalidConfiguration, "A remote live endpoint requires a dated price quote and a maximum USD amount.");
        }

        var reserved = price?.Estimate(limits.MaxInputTokens, limits.MaxOutputTokens) * maxRequests;
        if (price is not null && reserved > price.MaximumUsd)
        {
            return Reject(RunProblemCode.BudgetExceeded, "The maximum reserved cost exceeds the configured USD limit.");
        }

        return new RunAdmission(new RunPlan(scenario, configuration, inputEstimate, reserved, mcp), null);
    }

    public async Task<RunResult> ExecuteAsync(RunPlan plan, Action<string>? onDelta, CancellationToken cancellationToken, ToolApprover? approver = null)
    {
        var runId = Guid.NewGuid();
        var started = timeProvider.GetTimestamp();
        var configuration = plan.Configuration;
        var limits = configuration.Limits;
        var model = configuration.Profile;
        var text = new StringBuilder();
        var steps = new List<RunStep>(plan.MaxRequests);
        var responses = new List<string>(plan.MaxRequests);
        string? reportedModel = null;
        double? firstText = null;
        var chunks = 0;
        var estimatedInput = plan.EstimatedInputTokens;
        JsonElement? preparedEvidence = null;
        ToolExecutionSession? toolSession = null;
        var expiresAt = timeProvider.GetUtcNow().AddSeconds(limits.TimeoutSeconds);

        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(limits.TimeoutSeconds), timeProvider);
        using var combined = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, deadline.Token);
        var token = combined.Token;
        try
        {
            token.ThrowIfCancellationRequested();
            if (plan.McpScenario?.Execute is { } execute && plan.Mcp is { } localTarget)
            {
                var outcome = await execute(new McpRunContext(runId, localTarget, expiresAt, timeProvider, approver), token);
                token.ThrowIfCancellationRequested();
                AppendResponse(text, outcome.Text);
                var status = outcome.Problem?.Code switch
                {
                    null => RunStatus.Succeeded,
                    RunProblemCode.Timeout => RunStatus.TimedOut,
                    _ => RunStatus.Failed
                };
                return Finish(status, outcome.Problem, outcome.Evidence);
            }

            var prepared = plan.ContextMemory is { } contextMemory
                ? contextMemory.Prepare(configuration, timeProvider, token) : plan.PrepareInput?.Invoke(configuration, token);
            using var preparedResources = prepared?.Resources;
            token.ThrowIfCancellationRequested();
            preparedEvidence = prepared?.Evidence;
            if (prepared?.Problem is { } preparationProblem)
            {
                estimatedInput = 0;
                return Finish(RunStatus.Failed, preparationProblem);
            }

            if (prepared is { Prompt: null })
            {
                estimatedInput = 0;
                AppendResponse(text, prepared.Text ?? string.Empty);
                return Finish(RunStatus.Succeeded);
            }

            if (prepared is { Evaluate: null })
            {
                return Finish(RunStatus.Failed, new RunProblem(RunProblemCode.InvalidConfiguration, "The prepared prompt requires a response validator."));
            }

            IChatProvider? provider = null;
            var prompt = prepared?.Prompt ?? plan.InitialPrompt;
            if (plan.ToolWorkflow is { } toolWorkflow)
            {
                toolSession = new ToolExecutionSession(toolWorkflow, runId, timeProvider, expiresAt, approver, plan.Mcp);
                prompt = toolSession.ConfigureInitial(prompt);
            }

            while (true)
            {
                token.ThrowIfCancellationRequested();
                var promptProblem = CheckPrompt(prompt, plan.Operation, configuration, out var actualEstimate);
                if (promptProblem is not null)
                {
                    return Finish(RunStatus.Failed, promptProblem);
                }

                if (prepared is not null)
                {
                    estimatedInput = actualEstimate;
                }

                provider ??= createProvider(model);
                text.Clear();
                steps.Add(new RunStep(prompt.Stage, prompt.Revision, prompt.Fingerprint(), TokenUsage.Unknown));
                var request = new ChatRequest(prompt.Messages, limits.MaxOutputTokens, prompt.OutputFormat, prompt.Tools);
                var response = plan.Operation == ChatOperation.Streaming
                    ? new ChatResponse(string.Empty, await StreamAsync(provider, request))
                    : await provider.CompleteAsync(request, token);
                var terminal = response.Termination;
                if (plan.Operation != ChatOperation.Streaming)
                {
                    Record(terminal);
                    if (prepared is null)
                    {
                        AppendResponse(text, response.Text);
                    }
                }

                token.ThrowIfCancellationRequested();
                if (terminal.Usage.InputTokens > limits.MaxInputTokens || terminal.Usage.OutputTokens > limits.MaxOutputTokens ||
                    Cost(AggregateUsage(steps)) > limits.Price?.MaximumUsd)
                {
                    return Finish(RunStatus.Failed, new RunProblem(RunProblemCode.BudgetExceeded, "Reported usage exceeded the configured limits after dispatch."));
                }

                if (terminal.Reason == ChatStopReason.Refused)
                {
                    return Finish(RunStatus.Refused, new RunProblem(RunProblemCode.Refused, "The model refused or filtered the response."));
                }

                if (terminal.Reason == ChatStopReason.Truncated)
                {
                    return Finish(RunStatus.Truncated, new RunProblem(RunProblemCode.Truncated, "The model reached its output limit."));
                }

                var responseText = prepared is null ? text.ToString() : response.Text;
                if (responseText.Length > MaxResponseCharacters)
                {
                    return Finish(RunStatus.Failed, new RunProblem(RunProblemCode.ResponseLimitExceeded, "The response exceeded the local character limit."));
                }
                var calls = response.ToolCalls ?? [];
                if ((terminal.Reason == ChatStopReason.ToolCalls || calls.Count > 0) && toolSession is null)
                {
                    return Finish(RunStatus.Failed, new RunProblem(RunProblemCode.UnexpectedToolCall, "This demonstration cannot execute tools."));
                }

                PatternDecision decision;
                if (toolSession is not null)
                {
                    if ((terminal.Reason == ChatStopReason.ToolCalls) != (calls.Count > 0))
                    {
                        return Finish(RunStatus.Failed, new RunProblem(RunProblemCode.InvalidToolCall, "The provider returned an inconsistent tool call outcome."));
                    }

                    decision = await toolSession.AdvanceAsync(prompt, calls, responseText, token);
                }
                else if (plan.Workflow is { } workflow)
                {
                    responses.Add(responseText);
                    decision = workflow.Evaluate(responses.AsReadOnly());
                }
                else if (prepared?.Evaluate is { } evaluate)
                {
                    decision = evaluate(responseText, token);
                    preparedEvidence = decision.Value ?? preparedEvidence;
                    if (decision is { Problem: null, DisplayText: { } acceptedText })
                    {
                        AppendResponse(text, acceptedText);
                    }
                }
                else
                {
                    return string.IsNullOrWhiteSpace(responseText)
                        ? Finish(RunStatus.Failed, new RunProblem(RunProblemCode.InvalidResponse, "The provider completed without a usable text response."))
                        : Finish(RunStatus.Succeeded);
                }
                steps[^1] = steps[^1] with { Observation = decision.Observation, ProblemCode = decision.Problem?.Code };
                token.ThrowIfCancellationRequested();
                if (decision.Next is null)
                {
                    return decision.Problem is null
                        ? Finish(RunStatus.Succeeded, value: decision.Value)
                        : Finish(RunStatus.Failed, decision.Problem, prepared is null ? null : decision.Value);
                }

                if (steps.Count >= plan.MaxRequests)
                {
                    return Finish(RunStatus.Failed, new RunProblem(RunProblemCode.BudgetExceeded, "The workflow reached its request budget."));
                }

                prompt = decision.Next;
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return Finish(RunStatus.Cancelled, new RunProblem(RunProblemCode.Cancelled, "The caller cancelled the demonstration."));
        }
        catch (OperationCanceledException) when (deadline.IsCancellationRequested)
        {
            return Finish(RunStatus.TimedOut, new RunProblem(RunProblemCode.Timeout, "The demonstration deadline expired."));
        }
        catch (OperationCanceledException)
        {
            return Finish(RunStatus.Failed, new RunProblem(RunProblemCode.ProviderCancelled, "The provider cancelled independently of the caller and deadline."));
        }
        catch (ChatProviderException error)
        {
            return Finish(steps.Count == 0 ? RunStatus.Rejected : RunStatus.Failed, new RunProblem(error.Code, error.Message));
        }

        async Task<ChatTermination> StreamAsync(IChatProvider provider, ChatRequest request)
        {
            var dispatched = timeProvider.GetTimestamp();
            ChatTermination? terminal = null;
            await foreach (var update in provider.StreamAsync(request, token).WithCancellation(token))
            {
                token.ThrowIfCancellationRequested();
                if (terminal is not null)
                {
                    throw new ChatProviderException(RunProblemCode.InvalidResponse, "The stream emitted data after its terminal event.");
                }

                switch (update)
                {
                    case ChatUpdate.Text delta when delta.Value.Length > 0:
                        AppendResponse(text, delta.Value);
                        firstText ??= timeProvider.GetElapsedTime(dispatched).TotalMilliseconds;
                        chunks++;
                        onDelta?.Invoke(delta.Value);
                        break;
                    case ChatUpdate.Completed completed:
                        terminal = completed.Termination;
                        Record(terminal);
                        break;
                }
            }

            return terminal ?? throw new ChatProviderException(RunProblemCode.IncompleteStream, "The provider stream ended before its terminal event.");
        }

        void Record(ChatTermination terminal)
        {
            steps[^1] = steps[^1] with { Usage = terminal.Usage };
            reportedModel = terminal.ReportedModel;
        }

        decimal? Cost(TokenUsage usage) => limits.Price is { } price && usage.Source == UsageSource.Reported &&
            usage.InputTokens is { } input && usage.OutputTokens is { } output ? price.Estimate(input, output) : null;

        RunResult Finish(RunStatus status, RunProblem? problem = null, JsonElement? value = null)
        {
            var usage = AggregateUsage(steps);
            var metrics = new RunMetrics(timeProvider.GetElapsedTime(started).TotalMilliseconds, firstText, chunks, steps.Count, usage, Cost(usage));
            return new RunResult(runId, plan.PatternId, configuration.Mode, model.Provider, model.Model, status,
                text.ToString(), problem, metrics, reportedModel, plan.Operation, plan.MessageRoles, estimatedInput,
                plan.ReservedUsd, steps.AsReadOnly(), value ?? preparedEvidence, toolSession?.Summary, plan.Mcp);
        }
    }

    private static RunProblem? CheckPrompt(PatternPrompt prompt, ChatOperation operation, RunConfiguration configuration, out int tokens)
    {
        tokens = 0;
        if (!prompt.IsValid)
        {
            return new RunProblem(RunProblemCode.InvalidConfiguration, "The demonstration produced an invalid prompt.");
        }

        var capabilities = configuration.Profile.Capabilities;
        var textSupport = operation switch
        {
            ChatOperation.Streaming => capabilities.Streaming,
            ChatOperation.ToolCalling => capabilities.ToolCalling,
            _ => capabilities.Text
        };
        var outputSupport = prompt.OutputFormat switch
        {
            ChatOutputFormat.JsonObject => capabilities.JsonOutput,
            ChatOutputFormat.JsonSchema => capabilities.StructuredOutput,
            _ => CapabilityStatus.Supported
        };
        if (textSupport == CapabilityStatus.Unsupported || outputSupport == CapabilityStatus.Unsupported)
        {
            return new RunProblem(RunProblemCode.UnsupportedCapability, "The selected model profile does not support this demonstration.");
        }

        if (textSupport == CapabilityStatus.Unknown || outputSupport == CapabilityStatus.Unknown)
        {
            return new RunProblem(RunProblemCode.UnknownCapability, "The selected model profile does not declare the required capability.");
        }

        var estimate = prompt.EstimateInputTokens();
        if (estimate > configuration.Limits.MaxInputTokens)
        {
            return new RunProblem(RunProblemCode.BudgetExceeded, "The estimated input exceeds the input token limit.");
        }

        tokens = (int)estimate;
        if (configuration.Profile.ContextWindowTokens is { } contextWindow && tokens + configuration.Limits.MaxOutputTokens > contextWindow)
        {
            return new RunProblem(RunProblemCode.BudgetExceeded, "The estimated input and output limit exceed the declared model context window.");
        }

        return null;
    }

    private static TokenUsage AggregateUsage(IReadOnlyList<RunStep> steps)
    {
        if (steps.Count == 0)
        {
            return TokenUsage.Unknown;
        }

        var usage = steps[0].Usage;
        for (var index = 1; index < steps.Count; index++)
        {
            var current = steps[index].Usage;
            usage = new TokenUsage(Sum(usage.InputTokens, current.InputTokens), Sum(usage.OutputTokens, current.OutputTokens),
                usage.Source == current.Source ? usage.Source : UsageSource.Unknown);
        }

        return usage;
    }

    private static int? Sum(int? previous, int? current) =>
        (long?)previous + current is { } sum && sum is >= 0 and <= int.MaxValue ? (int)sum : null;

    private static RunAdmission Reject(RunProblemCode code, string message) => new(null, new RunProblem(code, message));

    private static void AppendResponse(StringBuilder text, string value)
    {
        if (value.Length > MaxResponseCharacters - text.Length)
        {
            throw new ChatProviderException(RunProblemCode.ResponseLimitExceeded, "The response exceeded the local character limit.");
        }

        text.Append(value);
    }
}
