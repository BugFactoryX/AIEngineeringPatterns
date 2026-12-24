namespace AIEngineeringPatterns.Tests.Console;

[Collection(LocalHostCollection.Name)]
public sealed class CliProcessTests
{
    [Fact]
    public async Task OfflineBatchUsesTheActualExecutableAndKeepsJsonOnStdout()
    {
        var (code, output, error) = await RunAsync(null, ["run", "--all", "--json"], timeout: LocalHostCollection.OfflineBatchDeadline);

        Assert.Equal(0, code);
        Assert.Empty(error);
        using var document = JsonDocument.Parse(output);
        Assert.Equal(73, document.RootElement.GetArrayLength());
        var catalog = PlannedCatalog.Load();
        var documentation = new PatternDocumentation(catalog, AppContext.BaseDirectory);
        var available = catalog.Patterns.Where(pattern => pattern.Status == PatternStatus.Available);
        var results = document.RootElement.EnumerateArray().ToArray();
        Assert.Equal(available.Select(pattern => pattern.Id), results.Select(entry => entry.GetProperty("patternId").GetString()));
        foreach (var (pattern, result) in available.Zip(results))
        {
            var guide = await documentation.ReadAsync(pattern, CancellationToken.None);
            var lesson = Assert.IsType<string>(guide.LessonMarkdown);
            var example = Assert.Single(lesson.Split("## Example Output\n").Skip(1));
            var json = Assert.Single(example.Split("```json\n").Skip(1)).Split("\n```")[0];
            using var expected = JsonDocument.Parse(json);
            Assert.False(string.IsNullOrWhiteSpace(expected.RootElement.GetProperty("text").GetString()), pattern.Id);
            AssertExcerpt(expected.RootElement, result, pattern.Id);
        }

        var recovery = Assert.Single(document.RootElement.EnumerateArray(),
            entry => entry.GetProperty("patternId").GetString() == "invalid-output-recovery");
        Assert.Equal("succeeded", recovery.GetProperty("status").GetString());
        Assert.Equal("outputSchemaFailed", recovery.GetProperty("steps")[0].GetProperty("problemCode").GetString());
        Assert.Equal("ORD-1042", recovery.GetProperty("value").GetProperty("reference").GetString());
        Assert.All(document.RootElement.EnumerateArray(), entry =>
        {
            Assert.Equal("offline", entry.GetProperty("mode").GetString());
            Assert.Equal("succeeded", entry.GetProperty("status").GetString());
        });
    }

    [Fact]
    public async Task RetrievalCliReturnsTheCitedAnswerAndOnlyShowsSourceTextOnRequest()
    {
        var defaultView = await RunAsync("run", "metadata-filtering", "--question", "Trail warranty", "--json");
        var sourceView = await RunAsync("run", "metadata-filtering", "--question", "Trail warranty", "--show-sources", "--json");

        Assert.Equal(0, defaultView.Code);
        Assert.Equal(0, sourceView.Code);
        Assert.Empty(defaultView.Error);
        Assert.Empty(sourceView.Error);
        using var omitted = JsonDocument.Parse(defaultView.Output);
        using var included = JsonDocument.Parse(sourceView.Output);
        var result = included.RootElement;
        Assert.Equal("Trail kit warranty lasts 18 months [trail-stock:2].", result.GetProperty("text").GetString());
        var evidence = result.GetProperty("value");
        var defaultEvidence = omitted.RootElement.GetProperty("value");
        Assert.All(defaultEvidence.GetProperty("documents").EnumerateArray(), item => Assert.False(item.TryGetProperty("markdown", out _)));
        Assert.All(defaultEvidence.GetProperty("chunks").EnumerateArray(), item => Assert.False(item.TryGetProperty("text", out _)));
        var actual = Assert.Single(evidence.GetProperty("documents").EnumerateArray(),
            item => item.GetProperty("id").GetString() == "trail-stock");
        Assert.Contains("Warranty months: 18", actual.GetProperty("markdown").GetString(), StringComparison.Ordinal);
        Assert.DoesNotContain(evidence.GetProperty("documents").EnumerateArray(),
            item => item.GetProperty("id").GetString() is "owner-stock" or "partner-stock" or "harbor-bulletin");
        Assert.Equal("trail-stock", evidence.GetProperty("answer").GetProperty("citation").GetProperty("documentId").GetString());
    }

    [Fact]
    public async Task PersistentConversationSurvivesSeparateProcessesAndCanBeDeleted()
    {
        using var home = new TestMemoryHome();
        var plan = await RunAsync(home.Path, ["run", "persistent-memory", "--memory-action", "save", "--session", "restart", "--plan", "--json"]);
        Assert.Equal(0, plan.Code);
        Assert.False(File.Exists(home.Database));

        var saved = await RunAsync(home.Path, ["run", "persistent-memory", "--memory-action", "save", "--session", "restart", "--json"]);
        var resumed = await RunAsync(home.Path, ["run", "persistent-memory", "--memory-action", "resume", "--session", "restart", "--show-history", "--json"]);
        var replay = await RunAsync(home.Path, ["run", "persistent-memory", "--memory-action", "resume", "--session", "restart", "--json"]);
        var deleted = await RunAsync(home.Path, ["run", "persistent-memory", "--memory-action", "delete", "--session", "restart", "--json"]);
        var missing = await RunAsync(home.Path, ["run", "persistent-memory", "--memory-action", "resume", "--session", "restart", "--json"]);

        Assert.All(new[] { saved, resumed, replay, deleted }, outcome =>
        {
            Assert.Equal(0, outcome.Code);
            Assert.Empty(outcome.Error);
        });
        Assert.True(File.Exists(home.Database));
        using var answer = JsonDocument.Parse(resumed.Output);
        var result = answer.RootElement;
        var evidence = result.GetProperty("value");
        Assert.Equal("Harbor kit stock is 12 units (turn 1).", result.GetProperty("text").GetString());
        Assert.Equal("sqlite", evidence.GetProperty("storage").GetString());
        Assert.True(Version.TryParse(evidence.GetProperty("sqliteVersion").GetString(), out _));
        Assert.Equal("restart", evidence.GetProperty("sessionId").GetString());
        Assert.Equal(1, evidence.GetProperty("restoredCompletedTurns").GetInt32());
        Assert.Equal(2, evidence.GetProperty("completedTurns").GetInt32());
        Assert.Equal("I counted 12 sellable Harbor kits.", evidence.GetProperty("conversationHistory")[0].GetProperty("user").GetString());
        using var repeated = JsonDocument.Parse(replay.Output);
        Assert.True(repeated.RootElement.GetProperty("value").GetProperty("replayed").GetBoolean());
        Assert.Equal(0, repeated.RootElement.GetProperty("metrics").GetProperty("attemptedRequests").GetInt32());
        using var removal = JsonDocument.Parse(deleted.Output);
        Assert.True(removal.RootElement.GetProperty("value").GetProperty("deleted").GetBoolean());
        using var absent = JsonDocument.Parse(missing.Output);
        Assert.Equal(1, missing.Code);
        Assert.Equal("memoryNotFound", absent.RootElement.GetProperty("problem").GetProperty("code").GetString());
    }

    [Fact]
    public async Task ConcurrentProcessesCannotDispatchTheSamePersistentTurnTwice()
    {
        using var home = new TestMemoryHome();
        string[] command = ["run", "persistent-memory", "--memory-action", "save", "--session", "concurrent", "--json"];

        var executions = await Task.WhenAll(RunAsync(home.Path, command), RunAsync(home.Path, command));

        using var first = JsonDocument.Parse(executions[0].Output);
        using var second = JsonDocument.Parse(executions[1].Output);
        var results = new[] { first.RootElement, second.RootElement };
        var modelRun = Assert.Single(results, result => result.GetProperty("metrics").GetProperty("attemptedRequests").GetInt32() > 0);
        Assert.Equal("succeeded", modelRun.GetProperty("status").GetString());
        var other = Assert.Single(results, result => result.GetProperty("metrics").GetProperty("attemptedRequests").GetInt32() == 0);
        if (other.GetProperty("status").GetString() == "succeeded")
        {
            Assert.True(other.GetProperty("value").GetProperty("replayed").GetBoolean());
        }
        else
        {
            Assert.Contains(other.GetProperty("problem").GetProperty("code").GetString(),
                new[] { "memoryConflict", "memoryUncertain", "memoryUnavailable" });
        }
    }

    [Fact]
    public async Task TruncatedPersistentTurnIsUncertainOnTheNextProcess()
    {
        using var home = new TestMemoryHome();
        var incomplete = await RunAsync(home.Path,
            ["run", "persistent-memory", "--memory-action", "save", "--session", "partial", "--max-output-tokens", "1", "--json"]);
        var resumed = await RunAsync(home.Path, ["run", "persistent-memory", "--memory-action", "resume", "--session", "partial", "--json"]);
        using var initial = JsonDocument.Parse(incomplete.Output);
        using var retry = JsonDocument.Parse(resumed.Output);

        Assert.Equal(1, incomplete.Code);
        Assert.Equal("truncated", initial.RootElement.GetProperty("status").GetString());
        Assert.Equal(1, resumed.Code);
        Assert.Equal("memoryUncertain", retry.RootElement.GetProperty("problem").GetProperty("code").GetString());
        Assert.Equal(0, retry.RootElement.GetProperty("metrics").GetProperty("attemptedRequests").GetInt32());
    }

    [Fact]
    public async Task CliReadsThePackagedLessonOutsideTheApplicationDirectory()
    {
        var (code, output, error) = await RunAsync("docs", "schema-constrained-generation", "--plain");

        Assert.Equal(0, code);
        Assert.Empty(error);
        Assert.Contains("Schema-Constrained Generation", output, StringComparison.Ordinal);
        Assert.Contains("Send the packaged schema through the provider", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task LivePreviewRevealsBudgetAndLeavesTheProviderUnresolved()
    {
        var (code, output, error) = await RunAsync("run", "invalid-output-recovery", "--mode", "live", "--provider", "ollama",
            "--model", "fixture", "--profile", "text", "--max-requests", "2", "--plan", "--json");

        Assert.Equal(0, code);
        Assert.Empty(error);
        using var document = JsonDocument.Parse(output);
        Assert.Equal("live", document.RootElement.GetProperty("mode").GetString());
        Assert.Equal(2, document.RootElement.GetProperty("expectedRequests").GetInt32());
        Assert.Equal("v1", document.RootElement.GetProperty("promptRevision").GetString());

        var denied = await RunAsync("run", "invalid-output-recovery", "--mode", "live", "--provider", "ollama",
            "--model", "fixture", "--profile", "text", "--plan");
        Assert.Equal(3, denied.Code);
        Assert.Empty(denied.Output);
        Assert.Contains("requires a budget of 2 model requests", denied.Error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null, 0)]
    [InlineData("simulate_reservation:KIT-2084", 0)]
    [InlineData("simulate_reservation:KIT-1042", 1)]
    public async Task CliDispatchesOnlyTheExplicitlyApprovedSyntheticReservation(string? approval, int executions)
    {
        string[] command = approval is null
            ? ["run", "human-approval-before-tool-execution", "--json"]
            : ["run", "human-approval-before-tool-execution", "--approve-tool", approval, "--json"];

        var (code, output, error) = await RunAsync(command);

        Assert.Equal(0, code);
        Assert.Empty(error);
        using var document = JsonDocument.Parse(output);
        var tools = document.RootElement.GetProperty("tools");
        Assert.Equal(executions, tools.GetProperty("attemptedExecutions").GetInt32());
        var item = tools.GetProperty("events")[0];
        Assert.Equal("KIT-1042", item.GetProperty("arguments").GetProperty("sku").GetString());
        Assert.Equal(executions == 1 ? "approved" : "denied", item.GetProperty("approval").GetString());
    }

    [Fact]
    public async Task ToolPreviewShowsTheOfferAndModelAndToolBudgets()
    {
        var (code, output, error) = await RunAsync("run", "sequential-tool-calling", "--mode", "live", "--provider", "ollama",
            "--model", "fixture", "--profile", "tools", "--max-requests", "3", "--plan", "--json");

        Assert.Equal(0, code);
        Assert.Empty(error);
        using var document = JsonDocument.Parse(output);
        Assert.Equal(3, document.RootElement.GetProperty("expectedRequests").GetInt32());
        Assert.Equal(2, document.RootElement.GetProperty("toolIterations").GetInt32());
        Assert.Equal(1, document.RootElement.GetProperty("toolLimits").GetProperty("maxParallelCalls").GetInt32());
        Assert.Equal("lookup_product", document.RootElement.GetProperty("offeredTools")[0].GetString());
    }

    [Fact]
    public async Task McpPreviewShowsTheChosenLocalServerAndExactProtocol()
    {
        var (code, output, error) = await RunAsync("run", "mcp-client", "--server", "reference",
            "--transport", "http", "--protocol", McpTarget.DiscoverVersion, "--plan", "--json");

        Assert.Equal(0, code);
        Assert.Empty(error);
        using var document = JsonDocument.Parse(output);
        var plan = document.RootElement;
        Assert.Equal(0, plan.GetProperty("expectedRequests").GetInt32());
        Assert.Equal("reference", plan.GetProperty("mcp").GetProperty("peerId").GetString());
        Assert.Equal(McpTarget.DiscoverVersion, plan.GetProperty("mcp").GetProperty("protocolVersion").GetString());
    }

    [Fact]
    public async Task McpServerRejectsANumericPeerAliasBeforeStartingATransport()
    {
        var (code, output, error) = await RunAsync(null, ["stdio", "0", "browse"], "aipatterns-mcp-server.dll");

        Assert.Equal(2, code);
        Assert.Empty(output);
        Assert.Contains("Usage: aipatterns-mcp-server", error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("catalog/lookup_product:KIT-1042", 1)]
    [InlineData("reference/lookup_product:KIT-1042", 0)]
    public async Task McpToolApprovalIsBoundToTheSelectedPeerAndSku(string approval, int executions)
    {
        var (code, output, error) = await RunAsync("run", "mcp-permission-boundaries", "--approve-tool", approval, "--json");

        Assert.Equal(0, code);
        Assert.Empty(error);
        using var document = JsonDocument.Parse(output);
        var evidence = document.RootElement.GetProperty("value");
        Assert.Equal(executions == 1, evidence.GetProperty("approved").GetBoolean());
        Assert.Equal(executions, evidence.GetProperty("executions").GetInt32());
        if (executions == 1)
        {
            Assert.Equal(12, evidence.GetProperty("result").GetProperty("sellable").GetInt32());
        }
    }

    [Fact]
    public async Task ADeterministicModelProposalUsesTheGovernedMcpToolOverHttp()
    {
        var (code, output, error) = await RunAsync("run", "mcp-tool-execution", "--transport", "http", "--protocol", McpTarget.DiscoverVersion, "--json");

        Assert.Equal(0, code);
        Assert.Empty(error);
        using var document = JsonDocument.Parse(output);
        Assert.Equal("The local MCP peer reports 12 sellable units of KIT-1042.", document.RootElement.GetProperty("text").GetString());
        Assert.Equal(2, document.RootElement.GetProperty("metrics").GetProperty("attemptedRequests").GetInt32());
        var tools = document.RootElement.GetProperty("tools");
        Assert.Equal(1, tools.GetProperty("attemptedExecutions").GetInt32());
        Assert.Equal(12, tools.GetProperty("events")[0].GetProperty("result").GetProperty("sellable").GetInt32());
    }

    [Fact]
    public async Task EachAvailablePatternHasAPackagedLesson()
    {
        string[] headings =
        [
            "Problem Statement", "Technical Background", "Pattern Overview", "Architecture Diagram",
            "Implementation Walkthrough", "Relevant Source Files", "Execution Instructions", "Example Output", "Testing",
            "Advantages and Disadvantages", "Security Considerations", "Performance Considerations", "Common Mistakes",
            "When to Use", "When Not to Use"
        ];
        var catalog = PlannedCatalog.Load();
        var documentation = new PatternDocumentation(catalog, AppContext.BaseDirectory);
        foreach (var pattern in catalog.Patterns.Where(pattern => pattern.Status == PatternStatus.Available))
        {
            var guide = await documentation.ReadAsync(pattern, CancellationToken.None);
            var lesson = Assert.IsType<string>(guide.LessonMarkdown);
            Assert.StartsWith($"**Available** · `{pattern.Id}`", lesson, StringComparison.Ordinal);
            Assert.Equal(headings, lesson.Split('\n')
                .Where(line => line.StartsWith("## ", StringComparison.Ordinal))
                .Select(line => line[3..]));
            Assert.Contains("```mermaid\nflowchart LR\n", lesson, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void RuntimePackageManifestMatchesThePackagedNotices()
    {
        var directory = AppContext.BaseDirectory;
        Assert.Contains("BugFactoryX", File.ReadAllText(Path.Combine(directory, "LICENSE")), StringComparison.Ordinal);
        var notices = File.ReadAllText(Path.Combine(directory, "THIRD-PARTY-NOTICES.txt"));
        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(directory, "aipatterns.deps.json")));
        var packages = manifest.RootElement.GetProperty("libraries").EnumerateObject()
            .Where(item => item.Value.GetProperty("type").GetString() == "package");
        Assert.NotEmpty(packages);
        foreach (var package in packages)
        {
            Assert.Contains(package.Name.Replace('/', ' '), notices, StringComparison.Ordinal);
        }
    }

    // The guide shows selected properties and leading array entries from the full result.
    private static void AssertExcerpt(JsonElement expected, JsonElement actual, string path)
    {
        Assert.True(expected.ValueKind == actual.ValueKind, $"{path} expected {expected.ValueKind}, got {actual.ValueKind}.");
        if (expected.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in expected.EnumerateObject())
            {
                var name = $"{path}.{property.Name}";
                Assert.True(actual.TryGetProperty(property.Name, out var value), $"Missing {name}.");
                AssertExcerpt(property.Value, value, name);
            }

            return;
        }

        if (expected.ValueKind == JsonValueKind.Array)
        {
            Assert.True(actual.GetArrayLength() >= expected.GetArrayLength(), $"Missing entries in {path}.");
            for (var index = 0; index < expected.GetArrayLength(); index++)
            {
                AssertExcerpt(expected[index], actual[index], $"{path}[{index}]");
            }

            return;
        }

        if (expected.ValueKind == JsonValueKind.Number && !expected.TryGetInt64(out _))
        {
            // Match the retrieval tests' precision for scores calculated by platform math libraries.
            const int scorePrecision = 12;
            Assert.Equal(expected.GetDouble(), actual.GetDouble(), scorePrecision);
            return;
        }

        Assert.True(JsonElement.DeepEquals(expected, actual), $"{path} expected {expected}, got {actual}.");
    }

    private static Task<(int Code, string Output, string Error)> RunAsync(params string[] args) => RunAsync(null, args);

    private static async Task<(int Code, string Output, string Error)> RunAsync(string? memoryHome, string[] args,
        string assemblyName = "aipatterns.dll", TimeSpan? timeout = null)
    {
        var directory = Directory.CreateTempSubdirectory("aipatterns-cli-");
        try
        {
            var start = new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
            {
                WorkingDirectory = directory.FullName,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            foreach (var variable in new[]
            {
                "OPENAI_API_KEY", "AIPATTERNS_COMPATIBLE_API_KEY", "AIPATTERNS_OLLAMA_API_KEY",
                "AIPATTERNS_MCP_BROWSE_TOKEN", "AIPATTERNS_MCP_READ_TOKEN", SqliteSessionStore.HomeVariable
            })
            {
                start.Environment.Remove(variable);
            }

            if (memoryHome is not null)
            {
                start.Environment[SqliteSessionStore.HomeVariable] = memoryHome;
            }

            start.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, assemblyName));
            foreach (var argument in args)
            {
                start.ArgumentList.Add(argument);
            }

            using var process = Process.Start(start) ?? throw new InvalidOperationException("The CLI process could not start.");
            using var deadline = new CancellationTokenSource(timeout ?? TimeSpan.FromSeconds(60));
            var output = process.StandardOutput.ReadToEndAsync(deadline.Token);
            var error = process.StandardError.ReadToEndAsync(deadline.Token);
            try
            {
                await process.WaitForExitAsync(deadline.Token);
                return (process.ExitCode, await output, await error);
            }
            finally
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                    await process.WaitForExitAsync();
                }
            }
        }
        finally
        {
            directory.Delete();
        }
    }
}
