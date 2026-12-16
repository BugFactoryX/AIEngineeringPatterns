namespace AIEngineeringPatterns.Console.Commands;

internal sealed class RuntimeCommands(PatternExecutionEngine execution, TextWriter output, TextWriter error)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    internal async Task<int> RunAsync(string[] args, CancellationToken cancellationToken)
    {
        RunArguments command;
        try
        {
            command = RunArguments.Parse(args);
        }
        catch (ArgumentException failure)
        {
            error.WriteLine($"error: {failure.Message} Use --help for usage.");
            return (int)ExitCode.InvalidInvocation;
        }

        if (command.All)
        {
            return await RunAllAsync(command, cancellationToken);
        }

        var admission = execution.Prepare(command.PatternId ?? string.Empty, command.Configuration);
        if (admission.Plan is not { } plan)
        {
            ReportRejection(admission, command.Json);
            return admission.Problem?.Code == RunProblemCode.PatternNotFound
                ? (int)ExitCode.InvalidInvocation : (int)ExitCode.AdmissionRejected;
        }

        if (command.Plan)
        {
            if (command.Json)
            {
                var configuration = plan.Configuration;
                var profile = configuration.Profile;
                output.WriteLine(JsonSerializer.Serialize(new RunPreview(plan.PatternId, configuration.Mode, profile.Provider, profile.Model,
                    profile.Endpoint?.GetLeftPart(UriPartial.Authority), profile.Capabilities, profile.ContextWindowTokens, plan.Operation, configuration.Limits,
                    plan.EstimatedInputTokens, plan.ReservedUsd, plan.MaxRequests, plan.PromptRevision, plan.PromptFingerprint,
                    plan.ToolLimits, plan.ToolIterations, plan.OfferedTools, plan.Mcp, configuration.Question, configuration.Memory), JsonOptions));
            }
            else
            {
                output.WriteLine(RuntimeText.Describe(plan));
            }

            return (int)ExitCode.Success;
        }

        var result = await ExecuteAsync(plan, command.Json, cancellationToken, command.Approval);
        if (command.Json)
        {
            output.WriteLine(RuntimeText.SafeJson(JsonSerializer.Serialize(result, JsonOptions)));
        }

        return (int)ToExitCode(result.Status);
    }

    private async Task<int> RunAllAsync(RunArguments command, CancellationToken cancellationToken)
    {
        var results = new List<RunResult>();
        foreach (var descriptor in execution.Registry.Available)
        {
            var admission = execution.Prepare(descriptor.Id, command.Configuration);
            if (admission.Plan is not { } plan)
            {
                ReportRejection(admission, command.Json);
                return (int)ExitCode.AdmissionRejected;
            }

            var result = await ExecuteAsync(plan, command.Json, cancellationToken);
            results.Add(result);
            if (result.Status == RunStatus.Cancelled)
            {
                break;
            }
        }

        if (command.Json)
        {
            output.WriteLine(RuntimeText.SafeJson(JsonSerializer.Serialize(results, JsonOptions)));
        }
        else
        {
            var succeeded = results.Count(result => result.Status == RunStatus.Succeeded);
            output.WriteLine($"Offline catalog: {succeeded}/{results.Count} succeeded.");
        }

        if (results.Any(result => result.Status == RunStatus.Cancelled))
        {
            return (int)ExitCode.Cancelled;
        }

        return results.All(result => result.Status == RunStatus.Succeeded) ? (int)ExitCode.Success : (int)ExitCode.Failed;
    }

    private async Task<RunResult> ExecuteAsync(RunPlan plan, bool json, CancellationToken cancellationToken, ApprovalIntent? approval = null)
    {
        Action<string>? stream = null;
        if (!json)
        {
            output.WriteLine(RuntimeText.Describe(plan));
            if (plan.Operation == ChatOperation.Streaming)
            {
                output.WriteLine("Response stream");
                stream = delta =>
                {
                    output.Write(RuntimeText.SafeTerminalText(delta));
                    output.Flush();
                };
            }
        }
        else if (plan.Configuration.Mode == ExecutionMode.Live)
        {
            error.WriteLine(RuntimeText.Describe(plan));
        }

        var result = await execution.ExecuteAsync(plan, stream, cancellationToken, approval is null ? null : ApproveExactTool(approval));
        if (!json)
        {
            if (result.Tools is { } tools)
            {
                output.WriteLine(RuntimeText.DescribeTools(tools));
            }

            if (stream is not null)
            {
                output.WriteLine();
            }
            else if (result.Text.Length > 0)
            {
                output.WriteLine(RuntimeText.SafeTerminalText(result.Text));
            }

            output.WriteLine(RuntimeText.Describe(result, plan));
        }

        return result;
    }

    private static ToolApprover ApproveExactTool(ApprovalIntent approval)
    {
        var arguments = JsonSerializer.SerializeToElement(new { sku = approval.Sku });
        return (request, token) =>
        {
            token.ThrowIfCancellationRequested();
            var ticket = request.Ticket;
            var approved = ticket.Tool == approval.Tool && ticket.Target == approval.Sku &&
                JsonElement.DeepEquals(arguments, request.Arguments);
            return ValueTask.FromResult(new ToolApprovalDecision(ticket, approved));
        };
    }

    private void ReportRejection(RunAdmission admission, bool json)
    {
        if (json)
        {
            output.WriteLine(JsonSerializer.Serialize(new RejectedRun(RunStatus.Rejected, admission.Problem), JsonOptions));
        }
        else
        {
            error.WriteLine($"error: {admission.Problem?.Message}");
        }
    }

    private static ExitCode ToExitCode(RunStatus status) => status switch
    {
        RunStatus.Succeeded => ExitCode.Success,
        RunStatus.Cancelled => ExitCode.Cancelled,
        RunStatus.Rejected => ExitCode.AdmissionRejected,
        _ => ExitCode.Failed
    };

    private sealed record RejectedRun(RunStatus Status, RunProblem? Problem);

    private sealed record RunPreview(
        string PatternId, ExecutionMode Mode, ProviderKind Provider, string Model, string? Endpoint, ModelCapabilities Capabilities, int? ContextWindowTokens,
        ChatOperation Operation, RunLimits Limits, int EstimatedInputTokens, decimal? ReservedUsd, int ExpectedRequests, string PromptRevision, string PromptFingerprint,
        ToolLimits? ToolLimits, int ToolIterations, IReadOnlyList<string> OfferedTools, McpTarget? Mcp,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Question,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] MemorySelection? Memory);
}
