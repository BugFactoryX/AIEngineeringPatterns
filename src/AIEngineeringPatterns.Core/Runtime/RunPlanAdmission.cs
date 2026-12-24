namespace AIEngineeringPatterns.Core.Runtime;

internal static class RunPlanAdmission
{
    internal static RunAdmission Prepare(PatternRegistry registry, string id, RunConfiguration configuration)
    {
        var pattern = string.IsNullOrEmpty(id) ? null : registry.Catalog.FindPattern(id);
        if (pattern is null)
        {
            return Reject(RunProblemCode.PatternNotFound, "Unknown pattern ID.");
        }

        var scenario = registry.FindScenario(pattern);
        if (scenario is null)
        {
            return Reject(RunProblemCode.PatternPlanned, "This pattern is Planned and has no runnable demonstration.");
        }

        if (configuration is null || configuration.Profile is not { } model || configuration.Limits is not { } limits)
        {
            return Reject(RunProblemCode.InvalidConfiguration, "A run requires a model profile and execution limits.");
        }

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

    internal static RunProblem? CheckPrompt(PatternPrompt prompt, ChatOperation operation, RunConfiguration configuration, out int tokens)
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

    private static RunAdmission Reject(RunProblemCode code, string message) => new(null, new RunProblem(code, message));
}
