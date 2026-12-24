namespace AIEngineeringPatterns.Tests.Console;

[Collection(LocalHostCollection.Name)]
public sealed class ConsoleApplicationTests
{
    // The test deadline detects blocked input and allows for fixture file I/O under parallel test load.
    private static readonly TimeSpan FixtureMenuDeadline = TimeSpan.FromSeconds(15);

    [Theory]
    [InlineData("--help")]
    [InlineData("help")]
    public async Task HelpPrintsTheCommandsWithoutWritingDiagnostics(string command)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var application = CreateApplication(output, error);

        var code = await application.RunAsync([command], CancellationToken.None);

        Assert.Equal(0, code);
        Assert.Contains("aipatterns --list", output.ToString(), StringComparison.Ordinal);
        Assert.Contains("aipatterns docs <pattern-id>", output.ToString(), StringComparison.Ordinal);
        Assert.Empty(error.ToString());
    }

    [Fact]
    public async Task NoninteractiveStartupPrintsHelpAndReturns()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var application = CreateApplication(output, error);

        var code = await application.RunAsync([], CancellationToken.None);

        Assert.Equal(0, code);
        Assert.Contains("Usage", output.ToString(), StringComparison.Ordinal);
        Assert.Empty(error.ToString());
    }

    [Theory]
    [InlineData("list")]
    [InlineData("--list")]
    public async Task FullListMatchesTheExactCatalogAndKeepsStderrEmpty(string command)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var application = CreateApplication(output, error);
        var expected = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "catalog.expected.tsv"));

        var code = await application.RunAsync([command], CancellationToken.None);

        Assert.Equal(0, code);
        Assert.Equal(expected.ReplaceLineEndings("\n"), output.ToString().ReplaceLineEndings("\n"));
        Assert.Empty(error.ToString());
    }

    [Fact]
    public async Task CategoryJsonKeepsSharedAvailableAndPlannedPatterns()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var catalog = PlannedCatalog.Load();
        var application = new ConsoleApplication(catalog, new PatternDocumentation(catalog, AppContext.BaseDirectory), CreateEngine(catalog), output, error);
        var expected = catalog.Patterns.Where(pattern => pattern.CategoryIds.Contains("ai-agents")).Select(pattern => pattern.Id);

        var code = await application.RunAsync(["list", "--category", "AI-AGENTS", "--json"], CancellationToken.None);
        using var json = JsonDocument.Parse(output.ToString());
        var patterns = json.RootElement.EnumerateArray().ToArray();

        Assert.Equal(0, code);
        Assert.Equal(expected, patterns.Select(pattern => pattern.GetProperty("id").GetString()));
        var shared = Assert.Single(patterns, pattern => pattern.GetProperty("id").GetString() == "prompt-chaining");
        Assert.Equal("Available", shared.GetProperty("status").GetString());
        Assert.Contains(patterns, pattern => pattern.GetProperty("status").GetString() == "Planned");
        Assert.Empty(error.ToString());
    }

    [Fact]
    public async Task DocsReadBothPackagedCategoriesForASharedPattern()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var application = CreateApplication(output, error);

        var code = await application.RunAsync(["docs", "prompt-chaining"], CancellationToken.None);
        var guide = output.ToString();

        Assert.Equal(0, code);
        Assert.StartsWith("# Prompt Chaining", guide, StringComparison.Ordinal);
        Assert.Contains("Status: Available", guide, StringComparison.Ordinal);
        Assert.Contains("Extract and verify the ticket's order reference", guide, StringComparison.Ordinal);
        Assert.Contains("## Prompt Engineering", guide, StringComparison.Ordinal);
        Assert.Contains("## AI Agents", guide, StringComparison.Ordinal);
        Assert.Empty(error.ToString());
    }

    [Fact]
    public async Task PlainDocsRenderWithoutHeadingMarkup()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var application = CreateApplication(output, error);

        var code = await application.RunAsync(["docs", "provider-abstraction", "--plain"], CancellationToken.None);
        var guide = output.ToString();

        Assert.Equal(0, code);
        Assert.StartsWith("Provider Abstraction", guide, StringComparison.Ordinal);
        Assert.DoesNotContain("## ", guide, StringComparison.Ordinal);
        Assert.Contains("LLM Integration", guide, StringComparison.Ordinal);
        Assert.Empty(error.ToString());
    }

    [Fact]
    public async Task MissingPackagedDocumentationProducesAGuideFailureOnStderr()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var catalog = PlannedCatalog.Load();
        var directory = Directory.CreateTempSubdirectory("aipatterns-missing-guide-");
        try
        {
            var application = new ConsoleApplication(catalog, new PatternDocumentation(catalog, directory.FullName),
                CreateEngine(catalog), output, error);

            var code = await application.RunAsync(["docs", "provider-abstraction"], CancellationToken.None);

            Assert.Equal(1, code);
            Assert.Empty(output.ToString());
            Assert.Contains("The packaged pattern guide could not be read.", error.ToString(), StringComparison.Ordinal);
        }
        finally
        {
            directory.Delete();
        }
    }

    [Theory]
    [InlineData("docs", "unknown")]
    [InlineData("docs", "../LICENSE")]
    [InlineData("--list", "--category")]
    [InlineData("list", "--missing")]
    [InlineData("list", "arbitrary")]
    public async Task InvalidCommandsWriteOnlyToStderr(string command, string argument)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var application = CreateApplication(output, error);

        var code = await application.RunAsync([command, argument], CancellationToken.None);

        Assert.Equal(2, code);
        Assert.Empty(output.ToString());
        Assert.StartsWith("error:", error.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task MenuShowsStatusAndExits()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var terminal = new TestConsole();
        terminal.Profile.Capabilities.Interactive = true;
        terminal.Input.PushKey(ConsoleKey.DownArrow);
        terminal.Input.PushKey(ConsoleKey.DownArrow);
        terminal.Input.PushKey(ConsoleKey.Enter);
        terminal.Input.PushKey(ConsoleKey.DownArrow);
        terminal.Input.PushKey(ConsoleKey.DownArrow);
        terminal.Input.PushKey(ConsoleKey.DownArrow);
        terminal.Input.PushKey(ConsoleKey.Enter);
        using var deadline = new CancellationTokenSource(FixtureMenuDeadline);
        var application = CreateApplication(output, error, terminal);

        var code = await application.RunAsync([], deadline.Token);

        Assert.Equal(0, code);
        Assert.Contains("Browse categories", terminal.Output, StringComparison.Ordinal);
        Assert.Contains("Development status", terminal.Output, StringComparison.Ordinal);
        Assert.Contains("Planned", terminal.Output, StringComparison.Ordinal);
        Assert.Contains("79", terminal.Output, StringComparison.Ordinal);
        Assert.Contains("Available", terminal.Output, StringComparison.Ordinal);
        Assert.Empty(error.ToString());
    }

    [Fact]
    public async Task MenuOpensACategoryGuideAndReturnsToTheMainMenu()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var terminal = new TestConsole();
        terminal.Profile.Capabilities.Interactive = true;
        terminal.Input.PushKey(ConsoleKey.Enter);
        terminal.Input.PushKey(ConsoleKey.Enter);
        terminal.Input.PushKey(ConsoleKey.DownArrow);
        terminal.Input.PushKey(ConsoleKey.Enter);
        terminal.Input.PushKey(ConsoleKey.Enter);
        terminal.Input.PushKey(ConsoleKey.Enter);
        for (var index = 0; index < 13; index++)
        {
            terminal.Input.PushKey(ConsoleKey.DownArrow);
        }
        terminal.Input.PushKey(ConsoleKey.Enter);
        terminal.Input.PushKey(ConsoleKey.DownArrow);
        terminal.Input.PushKey(ConsoleKey.DownArrow);
        terminal.Input.PushKey(ConsoleKey.DownArrow);
        terminal.Input.PushKey(ConsoleKey.Enter);
        using var deadline = new CancellationTokenSource(FixtureMenuDeadline);
        var application = CreateApplication(output, error, terminal);

        var code = await application.RunAsync([], deadline.Token);

        Assert.Equal(0, code);
        Assert.Contains("AI Engineering categories", terminal.Output, StringComparison.Ordinal);
        Assert.Contains("Provider Abstraction", terminal.Output, StringComparison.Ordinal);
        Assert.Contains("A demonstration that calls a vendor client directly", terminal.Output, StringComparison.Ordinal);
        Assert.Empty(error.ToString());
    }

    [Fact]
    public async Task LastCategoryGuideOmitsRepositoryNavigation()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var application = CreateApplication(output, error);

        var code = await application.RunAsync(["docs", "fine-tuning-dataset-preparation", "--plain"], CancellationToken.None);
        var guide = output.ToString();

        Assert.Equal(0, code);
        Assert.Contains("Advanced AI Engineering", guide, StringComparison.Ordinal);
        Assert.DoesNotContain("Project documentation", guide, StringComparison.Ordinal);
        Assert.DoesNotContain("[Roadmap]", guide, StringComparison.Ordinal);
        Assert.Empty(error.ToString());
    }

    [Fact]
    public async Task RunAllExecutesEveryAvailablePatternOffline()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var application = CreateApplication(output, error);

        using var deadline = new CancellationTokenSource(LocalHostCollection.OfflineBatchDeadline);
        var exit = await application.RunAsync(["run", "--all", "--json"], deadline.Token);

        using var result = JsonDocument.Parse(output.ToString());
        Assert.Equal(0, exit);
        var available = PlannedCatalog.Load().Patterns.Where(pattern => pattern.Status == PatternStatus.Available);
        Assert.Equal(73, result.RootElement.GetArrayLength());
        Assert.Equal(available.Select(pattern => pattern.Id), result.RootElement.EnumerateArray().Select(entry => entry.GetProperty("patternId").GetString()));
        Assert.All(result.RootElement.EnumerateArray(), entry =>
        {
            Assert.Equal("offline", entry.GetProperty("mode").GetString());
            Assert.Equal("succeeded", entry.GetProperty("status").GetString());
        });
        Assert.Empty(error.ToString());
    }

    [Fact]
    public async Task LivePlanReportsItsBudgetWithoutResolvingAnAdapter()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var application = CreateApplication(output, error);

        var exit = await application.RunAsync(["run", "streaming-responses", "--mode", "live", "--provider", "ollama",
            "--model", "fixture", "--profile", "streaming", "--plan", "--json"], CancellationToken.None);

        using var result = JsonDocument.Parse(output.ToString());
        Assert.Equal(0, exit);
        Assert.Equal("live", result.RootElement.GetProperty("mode").GetString());
        Assert.Equal(1, result.RootElement.GetProperty("expectedRequests").GetInt32());
        Assert.Empty(error.ToString());
    }

    [Fact]
    public async Task AProviderFlagCannotActivateLiveMode()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var application = CreateApplication(output, error);

        var exit = await application.RunAsync(["run", "provider-abstraction", "--provider", "openai"], CancellationToken.None);

        Assert.Equal(2, exit);
        Assert.Empty(output.ToString());
        Assert.Contains("--mode live", error.ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0, "Least privilege limits what a component can access")]
    [InlineData(1, "Order ORD-1042 is awaiting carrier pickup.")]
    [InlineData(2, "Parsed one JSON object.")]
    [InlineData(3, "The starter kit KIT-1042 has 12 sellable units.")]
    public async Task MenuRunsAnAvailableDemonstrationWithTheSelectedMockModel(int categoryIndex, string expected)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var terminal = new TestConsole();
        terminal.Profile.Capabilities.Interactive = true;
        terminal.Input.PushKey(ConsoleKey.Enter);
        for (var index = 0; index < categoryIndex; index++)
        {
            terminal.Input.PushKey(ConsoleKey.DownArrow);
        }
        terminal.Input.PushKey(ConsoleKey.Enter);
        terminal.Input.PushKey(ConsoleKey.DownArrow);
        terminal.Input.PushKey(ConsoleKey.Enter);
        terminal.Input.PushKey(ConsoleKey.DownArrow);
        terminal.Input.PushKey(ConsoleKey.Enter);
        terminal.Input.PushKey(ConsoleKey.DownArrow);
        terminal.Input.PushKey(ConsoleKey.Enter);
        terminal.Input.PushKey(ConsoleKey.Enter);
        for (var index = 0; index < 13; index++)
        {
            terminal.Input.PushKey(ConsoleKey.DownArrow);
        }
        terminal.Input.PushKey(ConsoleKey.Enter);
        terminal.Input.PushKey(ConsoleKey.DownArrow);
        terminal.Input.PushKey(ConsoleKey.DownArrow);
        terminal.Input.PushKey(ConsoleKey.DownArrow);
        terminal.Input.PushKey(ConsoleKey.Enter);
        using var deadline = new CancellationTokenSource(FixtureMenuDeadline);
        var application = CreateApplication(output, error, terminal);

        var exit = await application.RunAsync([], deadline.Token);

        Assert.Equal(0, exit);
        Assert.Contains("fixture-text", terminal.Output, StringComparison.Ordinal);
        Assert.Contains(expected, terminal.Output, StringComparison.Ordinal);
        Assert.Contains("Succeeded", terminal.Output, StringComparison.Ordinal);
        Assert.Empty(error.ToString());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task MenuRequestsApprovalForTheExactSimulatedReservation(bool approve)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var terminal = new TestConsole();
        terminal.Profile.Capabilities.Interactive = true;
        terminal.Input.PushKey(ConsoleKey.Enter);
        for (var index = 0; index < 3; index++)
        {
            terminal.Input.PushKey(ConsoleKey.DownArrow);
        }
        terminal.Input.PushKey(ConsoleKey.Enter);
        for (var index = 0; index < 12; index++)
        {
            terminal.Input.PushKey(ConsoleKey.DownArrow);
        }
        terminal.Input.PushKey(ConsoleKey.Enter);
        terminal.Input.PushKey(ConsoleKey.DownArrow);
        terminal.Input.PushKey(ConsoleKey.Enter);
        terminal.Input.PushKey(ConsoleKey.Enter);
        terminal.Input.PushTextWithEnter(approve ? "y" : "n");
        terminal.Input.PushKey(ConsoleKey.Enter);
        for (var index = 0; index < 13; index++)
        {
            terminal.Input.PushKey(ConsoleKey.DownArrow);
        }
        terminal.Input.PushKey(ConsoleKey.Enter);
        terminal.Input.PushKey(ConsoleKey.DownArrow);
        terminal.Input.PushKey(ConsoleKey.DownArrow);
        terminal.Input.PushKey(ConsoleKey.DownArrow);
        terminal.Input.PushKey(ConsoleKey.Enter);
        using var deadline = new CancellationTokenSource(FixtureMenuDeadline);
        var application = CreateApplication(output, error, terminal);

        var exit = await application.RunAsync([], deadline.Token);

        Assert.Equal(0, exit);
        Assert.Empty(error.ToString());
        Assert.Contains("Approve this simulated reservation?", terminal.Output, StringComparison.Ordinal);
        Assert.Contains("simulate_reservation for KIT-1042", terminal.Output, StringComparison.Ordinal);
        Assert.Contains(approve ? "SIM-KIT-1042" : "No reservation was made", terminal.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task MenuConnectsToTheSelectedMcpPeerAndDisplaysItsCapabilities()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var terminal = new TestConsole();
        terminal.Profile.Capabilities.Interactive = true;
        terminal.Input.PushKey(ConsoleKey.Enter);
        for (var index = 0; index < 4; index++)
        {
            terminal.Input.PushKey(ConsoleKey.DownArrow);
        }
        terminal.Input.PushKey(ConsoleKey.Enter);
        terminal.Input.PushKey(ConsoleKey.DownArrow);
        terminal.Input.PushKey(ConsoleKey.Enter);
        terminal.Input.PushKey(ConsoleKey.DownArrow);
        terminal.Input.PushKey(ConsoleKey.Enter);
        terminal.Input.PushKey(ConsoleKey.DownArrow);
        terminal.Input.PushKey(ConsoleKey.Enter);
        terminal.Input.PushKey(ConsoleKey.DownArrow);
        terminal.Input.PushKey(ConsoleKey.Enter);
        terminal.Input.PushKey(ConsoleKey.DownArrow);
        terminal.Input.PushKey(ConsoleKey.Enter);
        terminal.Input.PushKey(ConsoleKey.Enter);
        for (var index = 0; index < 13; index++)
        {
            terminal.Input.PushKey(ConsoleKey.DownArrow);
        }
        terminal.Input.PushKey(ConsoleKey.Enter);
        terminal.Input.PushKey(ConsoleKey.DownArrow);
        terminal.Input.PushKey(ConsoleKey.DownArrow);
        terminal.Input.PushKey(ConsoleKey.DownArrow);
        terminal.Input.PushKey(ConsoleKey.Enter);
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(25));
        var application = CreateApplication(output, error, terminal);

        var exit = await application.RunAsync([], deadline.Token);

        Assert.Equal(0, exit);
        Assert.Empty(error.ToString());
        Assert.Contains("aipatterns-reference", terminal.Output, StringComparison.Ordinal);
        Assert.Contains("2026-07-28", terminal.Output, StringComparison.Ordinal);
        Assert.Contains("lookup_product", terminal.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task MenuRunsACustomRetrievalQuestionAndCanRevealSourceText()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var terminal = new TestConsole();
        terminal.Profile.Capabilities.Interactive = true;
        terminal.Input.PushKey(ConsoleKey.Enter);
        for (var index = 0; index < 5; index++)
        {
            terminal.Input.PushKey(ConsoleKey.DownArrow);
        }

        terminal.Input.PushKey(ConsoleKey.Enter);
        terminal.Input.PushKey(ConsoleKey.DownArrow);
        terminal.Input.PushKey(ConsoleKey.Enter);
        terminal.Input.PushKey(ConsoleKey.DownArrow);
        terminal.Input.PushKey(ConsoleKey.DownArrow);
        terminal.Input.PushKey(ConsoleKey.Enter);
        terminal.Input.PushKey(ConsoleKey.Enter);
        terminal.Input.PushTextWithEnter("Trail warranty");
        terminal.Input.PushKey(ConsoleKey.Enter);
        for (var index = 0; index < 13; index++)
        {
            terminal.Input.PushKey(ConsoleKey.DownArrow);
        }

        terminal.Input.PushKey(ConsoleKey.Enter);
        terminal.Input.PushKey(ConsoleKey.DownArrow);
        terminal.Input.PushKey(ConsoleKey.DownArrow);
        terminal.Input.PushKey(ConsoleKey.DownArrow);
        terminal.Input.PushKey(ConsoleKey.Enter);
        using var deadline = new CancellationTokenSource(FixtureMenuDeadline);
        var application = CreateApplication(output, error, terminal);

        var exit = await application.RunAsync([], deadline.Token);

        Assert.Equal(0, exit);
        Assert.Empty(error.ToString());
        Assert.Contains("Trail kit warranty lasts 18 months", terminal.Output, StringComparison.Ordinal);
        Assert.Contains("Retrieval evidence", terminal.Output, StringComparison.Ordinal);
        Assert.Contains("Warranty months: 18", terminal.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task StructuredOutputWithARetrievalKeyKeepsItsOwnPresentation()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var catalog = PlannedCatalog.Load();
        var engine = new PatternExecutionEngine(new PatternRegistry(catalog, ApplicationScenarios.All), _ => new JsonReply(), TimeProvider.System);
        var application = new ConsoleApplication(catalog, new PatternDocumentation(catalog, AppContext.BaseDirectory), engine, output, error);

        var exit = await application.RunAsync(["run", "json-output"], CancellationToken.None);

        Assert.Equal(0, exit);
        Assert.Empty(error.ToString());
        Assert.Contains("""Result value {"retrieval":"ordinary data"}""", output.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("Retrieval evidence", output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task MenuRunsAMultiTurnConversationAndShowsItsHistoryOnRequest()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var terminal = new TestConsole();
        terminal.Profile.Capabilities.Interactive = true;
        terminal.Input.PushKey(ConsoleKey.Enter);
        for (var index = 0; index < 7; index++)
        {
            terminal.Input.PushKey(ConsoleKey.DownArrow);
        }

        terminal.Input.PushKey(ConsoleKey.Enter);
        terminal.Input.PushKey(ConsoleKey.DownArrow);
        terminal.Input.PushKey(ConsoleKey.Enter);
        terminal.Input.PushKey(ConsoleKey.DownArrow);
        terminal.Input.PushKey(ConsoleKey.DownArrow);
        terminal.Input.PushKey(ConsoleKey.Enter);
        terminal.Input.PushKey(ConsoleKey.Enter);
        terminal.Input.PushKey(ConsoleKey.Enter);
        for (var index = 0; index < 13; index++)
        {
            terminal.Input.PushKey(ConsoleKey.DownArrow);
        }

        terminal.Input.PushKey(ConsoleKey.Enter);
        terminal.Input.PushKey(ConsoleKey.DownArrow);
        terminal.Input.PushKey(ConsoleKey.DownArrow);
        terminal.Input.PushKey(ConsoleKey.DownArrow);
        terminal.Input.PushKey(ConsoleKey.Enter);
        using var deadline = new CancellationTokenSource(FixtureMenuDeadline);
        var application = CreateApplication(output, error, terminal);

        var exit = await application.RunAsync([], deadline.Token);

        Assert.Equal(0, exit);
        Assert.Empty(error.ToString());
        Assert.Contains("Conversation memory", terminal.Output, StringComparison.Ordinal);
        Assert.Contains("Harbor kit stock is 12 units (turn 6).", terminal.Output, StringComparison.Ordinal);
        Assert.Contains("I counted 12 sellable Harbor kits.", terminal.Output, StringComparison.Ordinal);
    }

    private static PatternExecutionEngine CreateEngine(PatternCatalog catalog) => new(
        new PatternRegistry(catalog, ApplicationScenarios.All),
        profile => profile.Provider == ProviderKind.Mock ? ApplicationScenarios.Mock(profile)
            : throw new InvalidOperationException("A console test must not resolve a live provider."), TimeProvider.System);

    private static ConsoleApplication CreateApplication(TextWriter output, TextWriter error, TestConsole? terminal = null)
    {
        var catalog = PlannedCatalog.Load();
        return new ConsoleApplication(catalog, new PatternDocumentation(catalog, AppContext.BaseDirectory), CreateEngine(catalog), output, error, terminal);
    }

    private sealed class JsonReply : IChatProvider
    {
        public Task<ChatResponse> CompleteAsync(ChatRequest request, CancellationToken cancellationToken) =>
            Task.FromResult(new ChatResponse("""{"retrieval":"ordinary data"}""", new ChatTermination(ChatStopReason.Completed, TokenUsage.Unknown)));

        public IAsyncEnumerable<ChatUpdate> StreamAsync(ChatRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
