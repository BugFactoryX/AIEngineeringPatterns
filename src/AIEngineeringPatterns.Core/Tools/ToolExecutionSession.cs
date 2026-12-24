namespace AIEngineeringPatterns.Core.Tools;

internal sealed class ToolExecutionSession(
    ToolWorkflow workflow, Guid runId, TimeProvider clock, DateTimeOffset expiresAt, ToolApprover? approver, McpTarget? mcp = null)
{
    private const int MaximumArgumentBytes = 1024;
    private const int MaximumResultBytes = 2048;
    private static readonly JsonDocumentOptions ArgumentOptions = new() { AllowDuplicateProperties = false, MaxDepth = 12 };
    private static readonly JsonSerializerOptions TranscriptJson = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    private readonly ToolRegistry _registry = workflow.CreateRegistry();
    private readonly List<ToolEvent> _events = [];
    private readonly Dictionary<string, CallResult> _settled = new(StringComparer.Ordinal);
    private readonly HashSet<string> _callIds = new(StringComparer.Ordinal);
    private readonly object _attemptGate = new();
    private int _round;
    private int _calls;
    private int _iterations;
    private int _attempts;
    private double _elapsed;
    private string? _relatedTarget;

    internal ToolRunSummary Summary => new(_iterations, _calls, _elapsed, _events.AsReadOnly());

    internal PatternPrompt ConfigureInitial(PatternPrompt prompt) => prompt with { Tools = Offer(workflow.Rounds[0]) };

    internal async Task<PatternDecision> AdvanceAsync(PatternPrompt prompt, IReadOnlyList<ToolCall> calls, string response,
        CancellationToken cancellationToken)
    {
        var started = clock.GetTimestamp();
        try
        {
            var round = _round < workflow.Rounds.Count ? workflow.Rounds[_round] : null;
            if (calls.Count == 0)
            {
                if (round?.RequiresCall == true)
                {
                    return Failure(RunProblemCode.ToolCallRequired, "The model completed without the required tool proposal.");
                }

                return string.IsNullOrWhiteSpace(response)
                    ? Failure(RunProblemCode.InvalidResponse, "The model completed without a final answer.")
                    : new PatternDecision(round is null ? "The model completed after observing tool results." : "The model answered without a tool call.");
            }

            _iterations++;
            _calls += calls.Count;
            if (round is null || prompt.Tools is null)
            {
                return Failure(RunProblemCode.UnexpectedToolCall, "No tool calls are authorized in this model turn.");
            }

            if (_calls > workflow.Limits.MaxCalls || calls.Count > workflow.Limits.MaxParallelCalls ||
                (calls.Count > 1 && !round.Offer.Parallel))
            {
                return Failure(RunProblemCode.BudgetExceeded, "The proposed tool batch exceeded its call or parallelism limit.");
            }

            if (calls.Any(call => call is null || !call.HasValidIdentity() || !_callIds.Add(call.Id)))
            {
                return Failure(RunProblemCode.InvalidToolCall, "The model supplied a malformed or repeated tool call ID.");
            }

            var candidates = new List<PreparedCall>(calls.Count);
            var rejected = new List<ToolEvent>();
            foreach (var call in calls)
            {
                var failure = Prepare(call, round, prompt.Tools, calls.Count > 1, out var prepared);
                if (failure is not null)
                {
                    rejected.Add(failure);
                }
                else if (prepared is not null)
                {
                    candidates.Add(prepared);
                }
            }

            if (rejected.Count > 0)
            {
                var withheld = candidates.Select(candidate => CreateEvent(candidate, ToolCallStatus.Rejected,
                    new RunProblem(RunProblemCode.ToolNotAllowed, "Dispatch was withheld because another call in the same batch was rejected.")));
                var byCallId = rejected.Concat(withheld).ToDictionary(item => item.CallId, StringComparer.Ordinal);
                _events.AddRange(calls.Select(call => byCallId[call.Id]));
                return ContinueOrStop(prompt, rejected[0].Problem!);
            }

            var dispatched = new Dictionary<string, Task<CallResult>>(StringComparer.Ordinal);
            var pending = new List<Task<CallResult>>(candidates.Count);
            foreach (var candidate in candidates)
            {
                if (_settled.TryGetValue(candidate.OperationId, out var previous))
                {
                    pending.Add(Task.FromResult(Reuse(candidate, previous)));
                }
                else if (dispatched.TryGetValue(candidate.OperationId, out var inFlight))
                {
                    pending.Add(ReuseAsync(candidate, inFlight));
                }
                else
                {
                    var execution = InvokeAsync(candidate, cancellationToken);
                    dispatched.Add(candidate.OperationId, execution);
                    pending.Add(execution);
                }
            }

            var results = await Task.WhenAll(pending);
            foreach (var result in results)
            {
                _events.Add(result.Event);
                if (result.Event.Status != ToolCallStatus.Deduplicated && result.Event.OperationId is { } operationId)
                {
                    _settled.Add(operationId, result);
                }
            }

            cancellationToken.ThrowIfCancellationRequested();
            var problem = results.Select(result => result.Event.Problem).FirstOrDefault(issue => issue is not null);
            if (problem is not null)
            {
                return ContinueOrStop(prompt, problem, results.Any(result => result.Event.Attempts.Count > 0));
            }

            _relatedTarget = results.Length == 1 ? results[0].RelatedTarget : null;
            var assistantCalls = candidates.Select(candidate => candidate.Call with
            {
                Arguments = candidate.Binding.Arguments.GetRawText()
            }).ToArray();
            var messages = prompt.Messages
                .Append(new ChatMessage(MessageRole.Assistant, string.Empty, assistantCalls))
                .Concat(candidates.Zip(results, (candidate, result) => new ChatMessage(MessageRole.Tool,
                    JsonSerializer.Serialize(new { result.Event.Status, result.Event.Result }, TranscriptJson),
                    ToolCallId: candidate.Call.HasProviderId ? result.Event.CallId : null, ToolName: result.Event.ToolName))).ToArray();

            _round++;
            var next = _round < workflow.Rounds.Count ? workflow.Rounds[_round] : null;
            return new PatternDecision("The host validated and observed the requested tools.",
                Next: new PatternPrompt(next?.Stage ?? "final-answer", prompt.Revision, messages, Tools: next is null ? null : Offer(next)));
        }
        finally
        {
            _elapsed += clock.GetElapsedTime(started).TotalMilliseconds;
        }
    }

    private ToolOffer Offer(ToolRound round) => round.Discover ? _registry.Discover(round.Permissions, round.Offer.Parallel) : round.Offer;

    private ToolEvent? Prepare(ToolCall call, ToolRound round, ToolOffer offer, bool parallel, out PreparedCall? prepared)
    {
        prepared = null;
        var tool = _registry.Find(call.Name);
        if (tool is null || !offer.Functions.Any(function => function.Name == call.Name))
        {
            return Rejected(ToolValidation.NotChecked, RunProblemCode.ToolNotAllowed, "The proposed tool was outside the current offer.");
        }

        if (string.IsNullOrEmpty(call.Arguments) || Encoding.UTF8.GetByteCount(call.Arguments) > MaximumArgumentBytes)
        {
            return Rejected(ToolValidation.Rejected, RunProblemCode.InvalidToolArguments, "Tool arguments exceeded their size limit or were missing.");
        }

        ToolBinding? binding;
        try
        {
            using var document = JsonDocument.Parse(call.Arguments, ArgumentOptions);
            binding = document.RootElement.ValueKind == JsonValueKind.Object ? tool.Bind(document.RootElement) : null;
        }
        catch (Exception error) when (error is JsonException or InvalidOperationException or ArgumentException or KeyNotFoundException)
        {
            binding = null;
        }

        if (binding is null)
        {
            return Rejected(ToolValidation.Rejected, RunProblemCode.InvalidToolArguments, "The tool arguments did not meet the input schema.");
        }

        var scopeAllowsTarget = round.Targets.Contains(binding.Target, StringComparer.Ordinal) &&
            (!round.FollowRelatedTarget || string.Equals(binding.Target, _relatedTarget, StringComparison.Ordinal));
        var argumentHash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(binding.Arguments.GetRawText())));
        var operation = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"{runId:N}/{call.Name}/{argumentHash}")));
        var candidate = new PreparedCall(call, tool.Definition.Effect, binding, operation, argumentHash, tool.ValidateOutput);
        if (!scopeAllowsTarget || (round.Permissions & tool.Definition.Permission) != tool.Definition.Permission ||
            (parallel && tool.Definition.Effect != ToolEffect.ReadOnly))
        {
            return CreateEvent(candidate, ToolCallStatus.Rejected,
                new RunProblem(RunProblemCode.ToolNotAllowed, "The tool, target, or execution mode was outside the granted scope."));
        }

        prepared = candidate;
        return null;

        ToolEvent Rejected(ToolValidation validation, RunProblemCode code, string message) =>
            new(call.Id, call.Name, null, null, validation, ToolApprovalStatus.NotRequested, ToolCallStatus.Rejected,
                new RunProblem(code, message), null, [], 0);
    }

    private async Task<CallResult> InvokeAsync(PreparedCall call, CancellationToken cancellationToken)
    {
        var started = clock.GetTimestamp();
        var attempts = new List<ToolAttempt>();
        var approval = call.Effect == ToolEffect.ReadOnly ? ToolApprovalStatus.NotRequired : ToolApprovalStatus.NotRequested;
        var duration = TimeSpan.FromSeconds(workflow.Limits.TimeoutSeconds);
        var operationExpiry = clock.GetUtcNow() + duration;
        var approvalExpiry = expiresAt < operationExpiry ? expiresAt : operationExpiry;
        using var toolTimeout = new CancellationTokenSource(duration, clock);
        using var combined = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, toolTimeout.Token);
        var token = combined.Token;
        try
        {
            token.ThrowIfCancellationRequested();
            if (call.Effect != ToolEffect.ReadOnly)
            {
                var ticket = new ToolApprovalTicket(runId, call.OperationId, call.Call.Name, call.Binding.Target, call.ArgumentHash, approvalExpiry);
                var approvalRequest = new ToolApprovalRequest(ticket, call.Binding.Arguments);
                if (!await ToolApproval.RequestAsync(approvalRequest, approver, clock, token))
                {
                    approval = ToolApprovalStatus.Denied;
                    return Finish(ToolCallStatus.Rejected, RunProblemCode.ToolApprovalDenied, "The operation required a current, matching approval.");
                }

                approval = ToolApprovalStatus.Approved;
            }

            var attemptLimit = call.Effect == ToolEffect.ReadOnly ? workflow.Limits.AttemptsPerCall : 1;
            for (var attempt = 1; attempt <= attemptLimit; attempt++)
            {
                token.ThrowIfCancellationRequested();
                if (!TryReserveAttempt())
                {
                    return Finish(ToolCallStatus.Failed, RunProblemCode.BudgetExceeded, "The tool execution attempt budget was exhausted.");
                }

                var attemptStarted = clock.GetTimestamp();
                try
                {
                    var response = await call.Binding.ExecuteAsync(new ToolInvocation(runId, call.OperationId, attempt, mcp), token);
                    token.ThrowIfCancellationRequested();
                    var invalid = response.Outcome == ToolOutcome.Succeeded && !IsValidResult(call, response.Output);
                    var status = response.Outcome == ToolOutcome.Succeeded && !invalid ? ToolCallStatus.Succeeded : ToolCallStatus.Failed;
                    var issue = invalid ? RunProblemCode.InvalidToolResult : response.Problem?.Code ?? RunProblemCode.ToolFailed;
                    attempts.Add(new ToolAttempt(attempt, clock.GetElapsedTime(attemptStarted).TotalMilliseconds, status,
                        status == ToolCallStatus.Succeeded ? null : issue));
                    if (status == ToolCallStatus.Succeeded)
                    {
                        return Finish(status, output: response.Output);
                    }

                    if (response.Outcome != ToolOutcome.TransientFailure || attempt == attemptLimit)
                    {
                        return Finish(status, issue, invalid ? "The tool returned an invalid result." :
                            response.Problem?.Message ?? "The tool reported an execution failure.");
                    }
                }
                catch (OperationCanceledException)
                {
                    var (status, code, message) = CancellationOutcome(cancellationToken, toolTimeout.Token);
                    attempts.Add(new ToolAttempt(attempt, clock.GetElapsedTime(attemptStarted).TotalMilliseconds, status, code));
                    return Finish(status, code, message);
                }
                catch (Exception error) when (error is InvalidOperationException or ArgumentException or JsonException)
                {
                    attempts.Add(new ToolAttempt(attempt, clock.GetElapsedTime(attemptStarted).TotalMilliseconds,
                        ToolCallStatus.Failed, RunProblemCode.ToolFailed));
                    return Finish(ToolCallStatus.Failed, RunProblemCode.ToolFailed, "The tool could not complete its operation.");
                }
            }

            return Finish(ToolCallStatus.Failed, RunProblemCode.ToolFailed, "The tool did not produce an outcome within the attempt limit.");
        }
        catch (OperationCanceledException)
        {
            var (status, code, message) = CancellationOutcome(cancellationToken, toolTimeout.Token);
            return Finish(status, code, message);
        }

        CallResult Finish(ToolCallStatus status, RunProblemCode? code = null, string? message = null, ToolOutput? output = null)
        {
            var problem = code is { } known && message is not null ? new RunProblem(known, message) : null;
            var evidence = CreateEvent(call, status, problem) with
            {
                Approval = approval,
                Result = output?.Data.Clone(),
                Attempts = attempts.AsReadOnly(),
                ElapsedMilliseconds = clock.GetElapsedTime(started).TotalMilliseconds,
                EffectUncertain = call.Effect != ToolEffect.ReadOnly && attempts.Count > 0 && status != ToolCallStatus.Succeeded
            };
            return new CallResult(evidence, output?.RelatedTarget);
        }
    }

    private bool TryReserveAttempt()
    {
        lock (_attemptGate)
        {
            if (_attempts >= workflow.Limits.MaxAttempts)
            {
                return false;
            }

            _attempts++;
            return true;
        }
    }

    private PatternDecision ContinueOrStop(PatternPrompt prompt, RunProblem problem, bool dispatchAttempted = false)
    {
        if (dispatchAttempted || problem.Code != workflow.ExpectedRejection)
        {
            return new PatternDecision(problem.Message, problem);
        }

        // A policy demonstration can show a model-facing observation without resending the rejected arguments.
        _round = workflow.Rounds.Count;
        var messages = prompt.Messages.Append(new ChatMessage(MessageRole.User,
            $"Host observation: {problem.Code}. The tool did not run. Explain this outcome without requesting another tool.")).ToArray();
        return new PatternDecision("The host rejected the operation before dispatch.", problem,
            new PatternPrompt("policy-outcome", prompt.Revision, messages));
    }

    private static bool IsValidResult(PreparedCall call, ToolOutput? output)
    {
        try
        {
            if (output is not { Data.ValueKind: JsonValueKind.Object })
            {
                return false;
            }

            var raw = output.Data.GetRawText();
            if (Encoding.UTF8.GetByteCount(raw) > MaximumResultBytes)
            {
                return false;
            }

            // JsonElement can defer decoding escaped strings until the result is written to the transcript.
            var encoded = JsonSerializer.SerializeToUtf8Bytes(output.Data);
            using var document = JsonDocument.Parse(encoded, new JsonDocumentOptions { AllowDuplicateProperties = false });
            return call.ValidateOutput(document.RootElement);
        }
        catch (Exception error) when (error is JsonException or InvalidOperationException or ArgumentException)
        {
            return false;
        }
    }

    private static (ToolCallStatus Status, RunProblemCode Code, string Message) CancellationOutcome(
        CancellationToken run, CancellationToken timeout) =>
        run.IsCancellationRequested ? (ToolCallStatus.Cancelled, RunProblemCode.Cancelled, "The run cancelled the tool operation.") :
        timeout.IsCancellationRequested ? (ToolCallStatus.TimedOut, RunProblemCode.ToolTimedOut, "The tool operation deadline expired.") :
        (ToolCallStatus.Failed, RunProblemCode.ToolFailed, "The tool cancelled independently of the run and its deadline.");

    private static PatternDecision Failure(RunProblemCode code, string message) => new(message, new RunProblem(code, message));

    private static ToolEvent CreateEvent(PreparedCall call, ToolCallStatus status, RunProblem? problem) =>
        new(call.Call.Id, call.Call.Name, call.OperationId, call.Binding.Arguments.Clone(), ToolValidation.Valid,
            call.Effect == ToolEffect.ReadOnly ? ToolApprovalStatus.NotRequired : ToolApprovalStatus.NotRequested, status, problem, null, [], 0);

    private static async Task<CallResult> ReuseAsync(PreparedCall call, Task<CallResult> pending) =>
        Reuse(call, await pending);

    private static CallResult Reuse(PreparedCall call, CallResult previous) =>
        previous with
        {
            Event = previous.Event with { CallId = call.Call.Id, Status = ToolCallStatus.Deduplicated, Attempts = [], ElapsedMilliseconds = 0 }
        };

    private sealed record PreparedCall(ToolCall Call, ToolEffect Effect, ToolBinding Binding, string OperationId, string ArgumentHash,
        Func<JsonElement, bool> ValidateOutput);

    private sealed record CallResult(ToolEvent Event, string? RelatedTarget);
}
