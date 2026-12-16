namespace AIEngineeringPatterns.Console.Presentation;

internal sealed class DemoMenu(PatternExecutionEngine execution, IAnsiConsole console)
{
    private enum DemoAction
    {
        Back,
        Offline,
        OfflineWithSources,
        OfflineWithHistory,
        SaveMemory,
        ResumeMemory,
        DeleteMemory,
        Live
    }

    internal async Task OpenAsync(PatternDescriptor pattern, CancellationToken cancellationToken)
    {
        var isMcp = pattern.CategoryIds.Contains("model-context-protocol");
        var isRetrieval = pattern.CategoryIds.Contains("retrieval-augmented-generation");
        var isMemory = pattern.CategoryIds.Contains("context-and-memory");
        DemoAction[] actions = pattern.Id switch
        {
            "persistent-memory" or "session-based-memory" =>
                [DemoAction.Back, DemoAction.Offline, DemoAction.OfflineWithHistory, DemoAction.SaveMemory, DemoAction.ResumeMemory, DemoAction.DeleteMemory],
            _ when isMemory => [DemoAction.Back, DemoAction.Offline, DemoAction.OfflineWithHistory],
            _ when isMcp => [DemoAction.Back, DemoAction.Offline],
            _ when isRetrieval => [DemoAction.Back, DemoAction.Offline, DemoAction.OfflineWithSources],
            _ => [DemoAction.Back, DemoAction.Offline, DemoAction.Live]
        };
        var action = await console.PromptAsync(new SelectionPrompt<DemoAction>()
            .Title("[bold]Demonstration[/]")
            .UseConverter(choice => choice switch
            {
                DemoAction.Offline when isMcp => "Connect to a local MCP peer",
                DemoAction.Offline when isRetrieval => "Search the local documents and generate a cited answer",
                DemoAction.Offline when isMemory => "Run a synthetic conversation",
                DemoAction.Offline => "Run offline with a simulated model",
                DemoAction.OfflineWithSources => "Run and show the source documents and chunks",
                DemoAction.OfflineWithHistory => "Run and show the conversation history",
                DemoAction.SaveMemory => "Save and inspect a synthetic turn",
                DemoAction.ResumeMemory => "Resume and inspect the saved session",
                DemoAction.DeleteMemory => "Delete a saved session",
                DemoAction.Live => "Configure an explicit live run",
                _ => "Back"
            })
            .AddChoices(actions), cancellationToken);
        if (action == DemoAction.Back)
        {
            return;
        }

        RunConfiguration? settings;
        try
        {
            settings = action == DemoAction.Live
                ? await ConfigureLiveAsync(cancellationToken)
                : isMcp ? await ConfigureMcpAsync(pattern, cancellationToken)
                : await ConfigureOfflineAsync(isRetrieval, action, cancellationToken);
        }
        catch (ArgumentException issue)
        {
            console.Write(new Text(issue.Message + Environment.NewLine));
            return;
        }

        if (settings is null)
        {
            return;
        }

        var admission = execution.Prepare(pattern.Id, settings);
        if (admission.Plan is not { } plan)
        {
            console.Write(new Text(admission.Problem?.Message + Environment.NewLine));
            return;
        }

        console.Write(new Text(RuntimeText.Describe(plan) + Environment.NewLine));
        if (settings.Mode == ExecutionMode.Live)
        {
            var approved = await console.PromptAsync(new ConfirmationPrompt($"Authorize up to {plan.MaxRequests} live model request(s)?") { DefaultValue = false }, cancellationToken);
            if (!approved)
            {
                console.WriteLine("Live execution declined.");
                return;
            }
        }

        Action<string>? stream = plan.Operation == ChatOperation.Streaming
            ? delta => console.Write(new Text(RuntimeText.SafeTerminalText(delta)))
            : null;
        var result = await execution.ExecuteAsync(plan, stream, cancellationToken, ConfirmToolAsync);
        if (result.Tools is { } tools)
        {
            console.Write(new Text(RuntimeText.DescribeTools(tools) + Environment.NewLine));
        }

        if (stream is null && result.Text.Length > 0)
        {
            console.Write(new Text(RuntimeText.SafeTerminalText(result.Text)));
        }

        console.WriteLine();
        console.Write(new Text(RuntimeText.Describe(result, plan) + Environment.NewLine));
    }

    private async Task<RunConfiguration?> ConfigureOfflineAsync(bool acceptsQuestion, DemoAction action, CancellationToken cancellationToken)
    {
        var model = action == DemoAction.DeleteMemory ? ModelProfile.StreamingFixture
            : await console.PromptAsync(new SelectionPrompt<string>().Title("Mock model")
            .AddChoices(ModelProfile.StreamingFixture, ModelProfile.TextFixture), cancellationToken);
        var question = acceptsQuestion
            ? await console.PromptAsync(new TextPrompt<string>("Retrieval question (Enter for the example)").AllowEmpty(), cancellationToken)
            : null;
        var memoryAction = action switch
        {
            DemoAction.SaveMemory => MemoryAction.Save,
            DemoAction.ResumeMemory => MemoryAction.Resume,
            DemoAction.DeleteMemory => MemoryAction.Delete,
            _ => MemoryAction.Demonstrate
        };
        MemorySelection? memory = action == DemoAction.OfflineWithHistory ? new MemorySelection(ShowHistory: true) : null;
        if (memoryAction != MemoryAction.Demonstrate)
        {
            var session = await console.PromptAsync(new TextPrompt<string>("Session ID")
                .DefaultValue(MemorySelection.DefaultSessionId), cancellationToken);
            if (!MemorySelection.IsValidSessionId(session))
            {
                throw new ArgumentException("Session IDs use lowercase letters, digits, and hyphens.");
            }

            if (memoryAction == MemoryAction.Delete &&
                !await console.PromptAsync(new ConfirmationPrompt($"Delete session {session}?") { DefaultValue = false }, cancellationToken))
            {
                return null;
            }

            memory = new MemorySelection(memoryAction, session, ShowHistory: memoryAction != MemoryAction.Delete);
        }

        return new RunConfiguration(ExecutionMode.Offline, ModelProfile.Offline(model), RunLimits.Default,
            Question: string.IsNullOrWhiteSpace(question) ? null : question, ShowSources: action == DemoAction.OfflineWithSources, Memory: memory);
    }

    private async ValueTask<ToolApprovalDecision> ConfirmToolAsync(ToolApprovalRequest request, CancellationToken cancellationToken)
    {
        var ticket = request.Ticket;
        var arguments = RuntimeText.SafeJson(JsonSerializer.Serialize(request.Arguments));
        console.Write(new Text($"Run {ticket.RunId} · operation {ticket.OperationId}{Environment.NewLine}" +
            $"{ticket.Tool} for {ticket.Target} · {arguments}{Environment.NewLine}" +
            $"Argument hash {ticket.ArgumentFingerprint} · expires {ticket.ExpiresAt:O}{Environment.NewLine}"));
        var question = ticket.Tool == "simulate_reservation" ? "Approve this simulated reservation?" : "Approve this MCP tool call?";
        var approved = await console.PromptAsync(new ConfirmationPrompt(question) { DefaultValue = false }, cancellationToken);
        return new ToolApprovalDecision(ticket, approved);
    }

    private async Task<RunConfiguration> ConfigureMcpAsync(PatternDescriptor pattern, CancellationToken cancellationToken)
    {
        var settings = new RunConfiguration(ExecutionMode.Offline, ModelProfile.Offline(), RunLimits.Default);
        var plan = execution.Prepare(pattern.Id, settings).Plan ?? throw new ArgumentException("This MCP profile could not be prepared.");
        var defaults = plan.Mcp ?? throw new ArgumentException("This pattern has no local MCP profile.");
        var peers = plan.RequiredMcpPeer is { } requiredPeer ? [requiredPeer] :
            new[] { defaults.Peer, defaults.Peer == McpPeer.Catalog ? McpPeer.Reference : McpPeer.Catalog };
        var peer = await console.PromptAsync(new SelectionPrompt<McpPeer>().Title("Local MCP server").AddChoices(peers), cancellationToken);
        var transports = plan.RequiredMcpTransport is { } requiredTransport ? [requiredTransport] :
            new[] { defaults.Transport, defaults.Transport == McpTransport.Stdio ? McpTransport.StreamableHttp : McpTransport.Stdio };
        var transport = await console.PromptAsync(new SelectionPrompt<McpTransport>().Title("MCP transport").AddChoices(transports), cancellationToken);
        var revision = await console.PromptAsync(new SelectionPrompt<McpRevision>().Title("MCP protocol")
            .UseConverter(choice => choice == McpRevision.Initialize ? McpTarget.InitializeVersion : McpTarget.DiscoverVersion)
            .AddChoices(defaults.Revision, defaults.Revision == McpRevision.Initialize ? McpRevision.Discover : McpRevision.Initialize), cancellationToken);
        return settings with { Mcp = new McpSelection(peer, transport, revision) };
    }

    private async Task<RunConfiguration> ConfigureLiveAsync(CancellationToken cancellationToken)
    {
        var provider = await console.PromptAsync(new SelectionPrompt<ProviderKind>()
            .Title("Live provider")
            .AddChoices(ProviderKind.OpenAI, ProviderKind.Ollama, ProviderKind.OpenAICompatible), cancellationToken);
        var model = await console.PromptAsync(new TextPrompt<string>("Model ID"), cancellationToken);
        var profile = await console.PromptAsync(new SelectionPrompt<LiveChatProfile>()
            .Title("Declared model capability")
            .AddChoices(LiveChatProfile.Text, LiveChatProfile.Streaming, LiveChatProfile.Json, LiveChatProfile.Structured, LiveChatProfile.Tools), cancellationToken);

        var endpoint = provider switch
        {
            ProviderKind.OpenAI => null,
            ProviderKind.Ollama => await console.PromptAsync(new TextPrompt<string>("Endpoint")
                .DefaultValue("http://127.0.0.1:11434/"), cancellationToken),
            _ => await console.PromptAsync(new TextPrompt<string>("Compatible API base URL"), cancellationToken)
        };
        var selected = ModelProfile.Live(provider, model, profile, endpoint);
        if (selected.Endpoint?.IsLoopback == true)
        {
            return new RunConfiguration(ExecutionMode.Live, selected, RunLimits.Default);
        }

        var maximum = await console.PromptAsync(new TextPrompt<string>("Maximum cost in USD"), cancellationToken);
        var input = await console.PromptAsync(new TextPrompt<string>("USD per million input tokens"), cancellationToken);
        var output = await console.PromptAsync(new TextPrompt<string>("USD per million output tokens"), cancellationToken);
        var date = await console.PromptAsync(new TextPrompt<string>("Rates date in YYYY-MM-DD"), cancellationToken);
        var quote = RunArguments.ReadQuote(maximum, input, output, date);
        return new RunConfiguration(ExecutionMode.Live, selected, RunLimits.Default with { Price = quote });
    }
}
