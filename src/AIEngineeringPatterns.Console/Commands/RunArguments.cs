namespace AIEngineeringPatterns.Console.Commands;

internal sealed record RunArguments(string? PatternId, bool All, bool Json, bool Plan, RunConfiguration Configuration, ApprovalIntent? Approval = null)
{
    private static readonly HashSet<string> ValueOptions = new(StringComparer.Ordinal)
    {
        "--mode", "--provider", "--model", "--profile", "--endpoint", "--max-input-tokens", "--max-output-tokens",
        "--timeout-seconds", "--max-requests", "--approve-tool", "--server", "--transport", "--protocol", "--question",
        "--context-window-tokens", "--max-cost-usd", "--input-usd-per-million", "--output-usd-per-million", "--rates-date",
        "--memory-action", "--session"
    };

    public static RunArguments Parse(string[] args)
    {
        if (args.Length < 2)
        {
            throw new ArgumentException("Supply a pattern ID or --all.");
        }

        if (args[1] == "--all")
        {
            if (args.Length > 2 && args is not ["run", "--all", "--json"])
            {
                throw new ArgumentException("Use run --all [--json] for the offline batch.");
            }

            return new RunArguments(null, true, args.Length == 3, false,
                new RunConfiguration(ExecutionMode.Offline, ModelProfile.Offline(), RunLimits.Default));
        }

        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        var flags = new HashSet<string>(StringComparer.Ordinal);
        for (var index = 2; index < args.Length; index++)
        {
            var option = args[index];
            if (option is "--json" or "--plan" or "--show-sources" or "--show-history")
            {
                if (!flags.Add(option))
                {
                    throw new ArgumentException("A flag was provided more than once.");
                }
            }
            else if (!ValueOptions.Contains(option) || index + 1 >= args.Length || args[index + 1].StartsWith("--", StringComparison.Ordinal) ||
                !values.TryAdd(option, args[++index]))
            {
                throw new ArgumentException("A run option is unknown, duplicated, or missing its value.");
            }
        }

        var settings = BuildConfiguration(values, flags);
        var approval = ReadApproval(args[1], values.GetValueOrDefault("--approve-tool"));
        return new RunArguments(args[1], false, flags.Contains("--json"), flags.Contains("--plan"), settings, approval);
    }

    private static RunConfiguration BuildConfiguration(IReadOnlyDictionary<string, string> values, IReadOnlySet<string> flags)
    {
        var mode = values.GetValueOrDefault("--mode") switch
        {
            null or "offline" => ExecutionMode.Offline,
            "live" => ExecutionMode.Live,
            _ => throw new ArgumentException("Select offline or live mode.")
        };
        var endpoint = values.GetValueOrDefault("--endpoint");
        var model = values.GetValueOrDefault("--model");
        var provider = values.GetValueOrDefault("--provider");
        var profile = values.GetValueOrDefault("--profile");
        var price = ReadPrice(values);

        ModelProfile configuration;
        if (mode == ExecutionMode.Offline)
        {
            if (provider is not (null or "mock") || endpoint is not null || profile is not null || price is not null ||
                values.ContainsKey("--context-window-tokens"))
            {
                throw new ArgumentException("Live endpoint, provider profile, and price options require --mode live.");
            }

            configuration = ModelProfile.Offline(model ?? ModelProfile.StreamingFixture);
        }
        else
        {
            var kind = provider switch
            {
                "openai" => ProviderKind.OpenAI,
                "ollama" => ProviderKind.Ollama,
                "openai-compatible" => ProviderKind.OpenAICompatible,
                _ => throw new ArgumentException("Live mode requires --provider openai, ollama, or openai-compatible.")
            };
            var selected = profile switch
            {
                "text" => LiveChatProfile.Text,
                "streaming" => LiveChatProfile.Streaming,
                "json" => LiveChatProfile.Json,
                "structured" => LiveChatProfile.Structured,
                "tools" => LiveChatProfile.Tools,
                _ => throw new ArgumentException("Live mode requires --profile text, streaming, json, structured, or tools.")
            };
            configuration = ModelProfile.Live(kind, model ?? throw new ArgumentException("Live mode requires --model."), selected, endpoint,
                values.ContainsKey("--context-window-tokens") ? ReadInt(values, "--context-window-tokens", 0) : null);
        }

        var limits = new RunLimits(
            ReadInt(values, "--max-input-tokens", RunLimits.Default.MaxInputTokens),
            ReadInt(values, "--max-output-tokens", RunLimits.Default.MaxOutputTokens),
            ReadInt(values, "--timeout-seconds", RunLimits.Default.TimeoutSeconds), price,
            ReadInt(values, "--max-requests", mode == ExecutionMode.Live ? 1 : RunLimits.Default.MaxRequests));
        return new RunConfiguration(mode, configuration, limits, ReadMcpSelection(values), values.GetValueOrDefault("--question"),
            flags.Contains("--show-sources"), ReadMemorySelection(values, flags.Contains("--show-history")));
    }

    private static MemorySelection? ReadMemorySelection(IReadOnlyDictionary<string, string> values, bool showHistory)
    {
        var id = values.GetValueOrDefault("--session");
        var action = values.GetValueOrDefault("--memory-action") switch
        {
            null => MemoryAction.Demonstrate,
            "save" => MemoryAction.Save,
            "resume" => MemoryAction.Resume,
            "delete" => MemoryAction.Delete,
            _ => throw new ArgumentException("Select save, resume, or delete for the memory action.")
        };
        return id is null && action == MemoryAction.Demonstrate && !showHistory ? null : new MemorySelection(action, id, showHistory);
    }

    private static McpSelection? ReadMcpSelection(IReadOnlyDictionary<string, string> values)
    {
        McpPeer? peer = values.GetValueOrDefault("--server") switch
        {
            null => null,
            "catalog" => McpPeer.Catalog,
            "reference" => McpPeer.Reference,
            _ => throw new ArgumentException("Select the catalog or reference local MCP server.")
        };
        McpTransport? transport = values.GetValueOrDefault("--transport") switch
        {
            null => null,
            "stdio" => McpTransport.Stdio,
            "http" => McpTransport.StreamableHttp,
            _ => throw new ArgumentException("Select stdio or http for the MCP transport.")
        };
        McpRevision? revision = values.GetValueOrDefault("--protocol") switch
        {
            null => null,
            McpTarget.InitializeVersion => McpRevision.Initialize,
            McpTarget.DiscoverVersion => McpRevision.Discover,
            _ => throw new ArgumentException("Select MCP protocol 2025-11-25 or 2026-07-28.")
        };
        return peer is null && transport is null && revision is null ? null : new McpSelection(peer, transport, revision);
    }

    private static ApprovalIntent? ReadApproval(string pattern, string? value)
    {
        if (value is null)
        {
            return null;
        }

        if (value.Split(':') is not [var tool, { Length: 8 } sku] ||
            !sku.StartsWith("KIT-", StringComparison.Ordinal) || !sku.Skip(4).All(char.IsAsciiDigit))
        {
            throw new ArgumentException("Provide --approve-tool with the registered tool and exact SKU.");
        }

        var eligible = tool switch
        {
            "simulate_reservation" => string.Equals(pattern, "human-approval-before-tool-execution", StringComparison.OrdinalIgnoreCase),
            "catalog/lookup_product" or "reference/lookup_product" =>
                string.Equals(pattern, "mcp-permission-boundaries", StringComparison.OrdinalIgnoreCase),
            _ => false
        };
        return eligible ? new ApprovalIntent(tool, sku) : throw new ArgumentException("The selected pattern cannot accept this tool approval.");
    }

    private static int ReadInt(IReadOnlyDictionary<string, string> values, string option, int fallback)
    {
        return !values.TryGetValue(option, out var value) ? fallback :
            int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number :
            throw new ArgumentException($"{option} requires a positive whole number.");
    }

    private static PriceQuote? ReadPrice(IReadOnlyDictionary<string, string> values)
    {
        var maximum = values.GetValueOrDefault("--max-cost-usd");
        var input = values.GetValueOrDefault("--input-usd-per-million");
        var output = values.GetValueOrDefault("--output-usd-per-million");
        var date = values.GetValueOrDefault("--rates-date");

        return maximum is null && input is null && output is null && date is null
            ? null
            : ReadQuote(maximum, input, output, date);
    }

    internal static PriceQuote ReadQuote(string? maximum, string? input, string? output, string? date)
    {
        if (!decimal.TryParse(maximum, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var maxUsd) ||
            !decimal.TryParse(input, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var inputUsd) ||
            !decimal.TryParse(output, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var outputUsd) ||
            !DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var asOf))
        {
            throw new ArgumentException("Give a maximum USD amount, both USD-per-million token rates, and a rates date in YYYY-MM-DD.");
        }

        return new PriceQuote(inputUsd, outputUsd, maxUsd, asOf);
    }
}

internal sealed record ApprovalIntent(string Tool, string Sku);
