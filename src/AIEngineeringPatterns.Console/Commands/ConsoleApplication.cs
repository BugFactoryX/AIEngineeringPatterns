namespace AIEngineeringPatterns.Console.Commands;

public sealed class ConsoleApplication(
    PatternCatalog catalog,
    PatternDocumentation documentation,
    PatternExecutionEngine execution,
    TextWriter output,
    TextWriter error,
    IAnsiConsole? interactiveConsole = null)
{
    private const string Help = """
        AIEngineeringPatterns — offline catalog

        Usage
          aipatterns --help
          aipatterns list [--category <id>] [--json]
          aipatterns --list [--category <id>] [--json]
          aipatterns docs <pattern-id> [--plain]
          aipatterns run <pattern-id> [--model fixture-stream|fixture-text] [--json]
          aipatterns run --all [--json]
          aipatterns run <retrieval-pattern-id> [--question <text>] [--show-sources] [--json]
          aipatterns run <context-memory-pattern-id> [--show-history] [--json]
          aipatterns run persistent-memory --memory-action save|resume|delete [--session <id>] [--show-history] [--json]
          aipatterns run <mcp-pattern-id> [--server catalog|reference] [--transport stdio|http] [--protocol <version>] [--plan] [--json]
          aipatterns run human-approval-before-tool-execution [--approve-tool simulate_reservation:KIT-1042]
          aipatterns run <pattern-id> --mode live --provider <id> --model <id> --profile text|streaming|json|structured|tools [--max-requests <n>] [--plan] [--json]

        Start without arguments in an interactive terminal to open the menu.
        Demonstrations use offline fixtures by default. See Getting Started for live endpoint and budget options.
        """;

    private const string ListHeader = "id\tname\tcategories\tstatus";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<int> RunAsync(string[] args, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (args.Length == 0 && interactiveConsole?.Profile.Capabilities.Interactive == true)
        {
            await new CatalogMenu(catalog, documentation, execution, interactiveConsole).RunAsync(cancellationToken);
            return (int)ExitCode.Success;
        }

        if (args.Length == 0 || args is ["--help"] or ["help"])
        {
            await output.WriteLineAsync(Help.AsMemory(), cancellationToken);
            return (int)ExitCode.Success;
        }

        return args[0] switch
        {
            "list" or "--list" => await ListAsync(args, cancellationToken),
            "docs" => await ShowDocumentationAsync(args, cancellationToken),
            "run" => await new RuntimeCommands(execution, output, error).RunAsync(args, cancellationToken),
            _ => await InvalidAsync("Unknown command.", cancellationToken)
        };
    }

    private async Task<int> ListAsync(string[] args, CancellationToken cancellationToken)
    {
        PatternCategory? category = null;
        var asJson = false;
        for (var index = 1; index < args.Length; index++)
        {
            switch (args[index])
            {
                case "--category" when category is null && index + 1 < args.Length:
                    category = catalog.FindCategory(args[++index]);
                    if (category is null)
                    {
                        return await InvalidAsync("Unknown category ID.", cancellationToken);
                    }

                    break;
                case "--json" when !asJson:
                    asJson = true;
                    break;
                default:
                    return await InvalidAsync("Usage aipatterns list [--category <id>] [--json].", cancellationToken);
            }
        }

        var patterns = category is null ? catalog.Patterns : catalog.GetPatterns(category);
        if (asJson)
        {
            var rows = patterns.Select(pattern => new CatalogRow(pattern.Id, pattern.Name, pattern.CategoryIds, pattern.Status.ToString()));
            await output.WriteLineAsync(JsonSerializer.Serialize(rows, JsonOptions).AsMemory(), cancellationToken);
            return (int)ExitCode.Success;
        }

        await output.WriteLineAsync(ListHeader.AsMemory(), cancellationToken);
        foreach (var pattern in patterns)
        {
            var row = string.Join('\t', pattern.Id, pattern.Name, string.Join(',', pattern.CategoryIds), pattern.Status.ToString());
            await output.WriteLineAsync(row.AsMemory(), cancellationToken);
        }

        return (int)ExitCode.Success;
    }

    private async Task<int> ShowDocumentationAsync(string[] args, CancellationToken cancellationToken)
    {
        if (args.Length != 2 && args is not ["docs", _, "--plain"])
        {
            return await InvalidAsync("Usage aipatterns docs <pattern-id> [--plain].", cancellationToken);
        }

        var pattern = catalog.FindPattern(args[1]);
        if (pattern is null)
        {
            return await InvalidAsync("Unknown pattern ID.", cancellationToken);
        }

        PatternGuide guide;
        try
        {
            guide = await documentation.ReadAsync(pattern, cancellationToken);
        }
        catch (Exception issue) when (issue is InvalidDataException or IOException or UnauthorizedAccessException)
        {
            await error.WriteLineAsync("error: The packaged pattern guide could not be read.".AsMemory(), cancellationToken);
            return (int)ExitCode.Failed;
        }

        await output.WriteLineAsync(GuideText.Format(guide, plain: args.Length == 3).AsMemory(), cancellationToken);
        return (int)ExitCode.Success;
    }

    private async Task<int> InvalidAsync(string message, CancellationToken cancellationToken)
    {
        await error.WriteLineAsync($"error: {message} Use --help for usage.".AsMemory(), cancellationToken);
        return (int)ExitCode.InvalidInvocation;
    }

    private sealed record CatalogRow(string Id, string Name, IReadOnlyList<string> Categories, string Status);
}
