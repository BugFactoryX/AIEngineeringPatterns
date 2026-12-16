namespace AIEngineeringPatterns.Console.Presentation;

internal static class RuntimeText
{
    internal static string Describe(RunPlan plan)
    {
        var configuration = plan.Configuration;
        var peer = plan.Mcp is { } mcp
            ? $"Local MCP {mcp.PeerId} · {mcp.Transport} · protocol {mcp.ProtocolVersion}"
            : null;
        if (plan.Operation == ChatOperation.LocalMcp)
        {
            return $"{plan.PatternId}{Environment.NewLine}{plan.LearningGoal}{Environment.NewLine}{peer}{Environment.NewLine}" +
                $"Deadline {configuration.Limits.TimeoutSeconds} s";
        }

        var model = configuration.Profile;
        var limits = configuration.Limits;
        var endpoint = model.Endpoint?.GetLeftPart(UriPartial.Authority) ?? "local fixture";
        var price = plan.ReservedUsd is { } reserved ? $"{Usd(reserved)} (quoted {limits.Price?.AsOf:yyyy-MM-dd})" : "not quoted";
        var toolBounds = plan.ToolLimits is { } toolLimits
            ? Environment.NewLine + $"Offered tools {string.Join(", ", plan.OfferedTools)} · up to {plan.ToolIterations} tool turn(s), " +
                $"{toolLimits.MaxCalls} calls, {toolLimits.MaxAttempts} attempts, {toolLimits.MaxParallelCalls} parallel and {toolLimits.TimeoutSeconds} s per operation"
            : string.Empty;
        return $"""
            {plan.PatternId} · {configuration.Mode} · {model.Provider}/{model.Model}
            {plan.LearningGoal}
            {plan.Operation} · roles {string.Join(", ", plan.MessageRoles)}
            Endpoint {endpoint} · streaming {model.Capabilities.Streaming} · JSON {model.Capabilities.JsonOutput} · schema {model.Capabilities.StructuredOutput} · tools {model.Capabilities.ToolCalling} ({model.Capabilities.Source})
            Up to {plan.MaxRequests} model request(s) · per request {limits.MaxInputTokens} input tokens and {limits.MaxOutputTokens} output tokens · {limits.TimeoutSeconds} s total
            Initial prompt revision {plan.PromptRevision}
            Estimated input {plan.EstimatedInputTokens} tokens · context window {model.ContextWindowTokens?.ToString(CultureInfo.InvariantCulture) ?? "unknown"} · reserved cost {price}
            """ + toolBounds + (peer is null ? string.Empty : Environment.NewLine + peer);
    }

    internal static string Describe(RunResult result, RunPlan plan)
    {
        var metrics = result.Metrics;
        var firstText = metrics.FirstTextMilliseconds is { } first ? Milliseconds(first) : "n/a";
        var usage = metrics.Usage;
        var cost = metrics.EstimatedCostUsd is { } estimate ? Usd(estimate) : "n/a";
        var issue = result.Problem is { } problem ? $" · {problem.Code}: {problem.Message}" : string.Empty;
        var steps = result.Steps.Select(step =>
        {
            var observation = step.Observation is { } detail ? $" · {detail}" : string.Empty;
            return $"{step.Stage} ({step.PromptRevision}, {step.PromptFingerprint[..12]}){observation}";
        });
        var evidence = string.Join(Environment.NewLine, steps);
        var value = string.Empty;
        if (result.Value is { } accepted)
        {
            var label = plan.IsContextMemory ? "Conversation memory" + Environment.NewLine :
                plan.HasPreparedInput ? "Retrieval evidence" + Environment.NewLine : "Result value ";
            value = Environment.NewLine + label + DisplayValue(accepted,
                result.Operation == ChatOperation.LocalMcp || plan.HasPreparedInput || plan.IsContextMemory);
        }
        return $"""
            {result.Status}{issue}
            Run {result.RunId} · {result.Mode}
            Elapsed {Milliseconds(metrics.ElapsedMilliseconds)} · first text {firstText} · {metrics.ResponseChunks} chunks
            Requests attempted {metrics.AttemptedRequests} · input {usage.InputTokens?.ToString(CultureInfo.InvariantCulture) ?? "unknown"} · output {usage.OutputTokens?.ToString(CultureInfo.InvariantCulture) ?? "unknown"} ({usage.Source})
            Estimated service cost {cost}
            """ + (evidence.Length == 0 ? string.Empty : Environment.NewLine + evidence) + value;
    }

    private static string DisplayValue(JsonElement value, bool indent)
    {
        if (!indent)
        {
            return SafeJson(JsonSerializer.Serialize(value));
        }

        // Discovery and document evidence is rendered as literal JSON data.
        var data = JsonSerializer.Serialize(value, new JsonSerializerOptions { WriteIndented = true });
        return string.Join(Environment.NewLine, data.Split('\n').Select(line => SafeJson(line.TrimEnd('\r'))));
    }

    internal static string DescribeTools(ToolRunSummary tools)
    {
        var text = new StringBuilder();
        text.Append($"Tool calls {tools.Calls} · executions {tools.AttemptedExecutions} · turns {tools.Iterations} · {Milliseconds(tools.ElapsedMilliseconds)}");
        foreach (var item in tools.Events)
        {
            text.AppendLine().Append($"{item.ToolName} [{item.CallId}] · {item.Status} · validation {item.Validation} · approval {item.Approval} · {Milliseconds(item.ElapsedMilliseconds)}");
            if (item.OperationId is { } operation)
            {
                text.AppendLine().Append("  Operation ").Append(operation);
            }

            if (item.Arguments is { } arguments)
            {
                text.AppendLine().Append("  Arguments ").Append(SafeJson(JsonSerializer.Serialize(arguments)));
            }

            foreach (var attempt in item.Attempts)
            {
                text.AppendLine().Append($"  Attempt {attempt.Number} · {attempt.Status} · {Milliseconds(attempt.ElapsedMilliseconds)}");
            }

            if (item.Result is { } result)
            {
                text.AppendLine().Append("  Result ").Append(SafeJson(JsonSerializer.Serialize(result)));
            }

            if (item.Problem is { } problem)
            {
                text.AppendLine().Append($"  {problem.Code} · {problem.Message}");
            }

            if (item.EffectUncertain)
            {
                text.AppendLine().Append("  Simulated effect is uncertain.");
            }
        }

        return text.ToString();
    }

    internal static string SafeTerminalText(string value) =>
        string.Concat(value.Where(character => !char.IsControl(character) || character is '\n' or '\t'));

    internal static string SafeJson(string serialized)
    {
        // JsonElement can retain literal control characters when written as JSON.
        var escaped = new StringBuilder(serialized.Length);
        foreach (var character in serialized)
        {
            if (char.IsControl(character))
            {
                escaped.Append("\\u").Append(((int)character).ToString("X4", CultureInfo.InvariantCulture));
            }
            else
            {
                escaped.Append(character);
            }
        }

        return escaped.ToString();
    }

    private static string Milliseconds(double value) => value.ToString("F1", CultureInfo.InvariantCulture) + " ms";

    private static string Usd(decimal value) => value.ToString("0.########", CultureInfo.InvariantCulture) + " USD";
}
