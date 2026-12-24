namespace AIEngineeringPatterns.Tests.PromptEngineering;

public sealed class PromptPatternTests
{
    [Theory]
    [InlineData("prompt-template", "Order ORD-1042 is awaiting carrier pickup.", "rendered-template", 1)]
    [InlineData("prompt-composition", "We are checking the tracking delay for order ORD-1042.", "composed-prompt", 1)]
    [InlineData("prompt-versioning", "technical", "versioned-prompt", 1)]
    [InlineData("system-prompt-separation", "Delayed shipment tracking.", "separate-roles", 1)]
    [InlineData("few-shot-prompting", "delivery", "few-shot", 1)]
    [InlineData("zero-shot-prompting", "delivery", "zero-shot", 1)]
    [InlineData("context-injection", "The next status review is Tuesday at 14:00 UTC.", "injected-context", 1)]
    [InlineData("prompt-chaining", "We will check the tracking update for ORD-1042.", "extract-reference", 2)]
    [InlineData("prompt-optimization", "delivery", "baseline", 2)]
    [InlineData("structured-instructions", "Next action: Check carrier tracking for ORD-1042.", "structured-instructions", 1)]
    public async Task PromptPatternsReturnTheirGoldenOfflineResult(string id, string expected, string stage, int requests)
    {
        var engine = new PatternExecutionEngine(new PatternRegistry(PlannedCatalog.Load(), ApplicationScenarios.All),
            profile => new DeterministicMockProvider(profile), TimeProvider.System);
        var configuration = new RunConfiguration(ExecutionMode.Offline, ModelProfile.Offline(), RunLimits.Default);
        var plan = Assert.IsType<RunPlan>(engine.Prepare(id, configuration).Plan);

        var result = await engine.ExecuteAsync(plan, null, CancellationToken.None);

        Assert.Equal(RunStatus.Succeeded, result.Status);
        Assert.Equal(expected, result.Text);
        Assert.Equal(requests, result.Metrics.AttemptedRequests);
        Assert.Equal(stage, result.Steps[0].Stage);
        Assert.Equal(UsageSource.Simulated, result.Metrics.Usage.Source);
        Assert.Equal(result.Steps.Sum(step => step.Usage.TotalTokens), result.Metrics.Usage.TotalTokens);
        Assert.Equal(plan.PromptFingerprint, result.Steps[0].PromptFingerprint);

        if (id == "prompt-optimization")
        {
            var score = Assert.IsType<JsonElement>(result.Value);
            Assert.Equal("delivery", score.GetProperty("expected").GetString());
            Assert.False(score.GetProperty("baselineMatched").GetBoolean());
            Assert.True(score.GetProperty("candidateMatched").GetBoolean());
            Assert.Equal(new[] { "v1", "v2" }, result.Steps.Select(step => step.PromptRevision));
            Assert.NotEqual(result.Steps[0].PromptFingerprint, result.Steps[1].PromptFingerprint);
        }
    }

    [Fact]
    public void TemplateSubstitutesOnlySlotsInTheSource()
    {
        var template = new PromptTemplate("{{first}} and {{second}} and {{first}}");
        var variables = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["first"] = "{{second}}",
            ["second"] = "value"
        };

        Assert.Equal("{{second}} and value and {{second}}", template.Render(variables));
    }

    [Theory]
    [InlineData("{{BAD}}")]
    [InlineData("{{ name }}")]
    [InlineData("broken {{")]
    [InlineData("dangling }}")]
    public void TemplateRejectsMalformedSlots(string text) =>
        Assert.Throws<FormatException>(() => new PromptTemplate(text).Render(new Dictionary<string, string>()));

    [Fact]
    public void TemplateRejectsMissingAndUnusedVariables()
    {
        var template = new PromptTemplate("{{name}}");
        var variables = new Dictionary<string, string> { ["extra"] = "data" };
        Assert.Throws<ArgumentException>(() => template.Render(variables));
        variables["name"] = "data";
        Assert.Throws<ArgumentException>(() => template.Render(variables));
    }

    [Fact]
    public void TemplateRejectsANullVariableValue()
    {
        var template = new PromptTemplate("{{name}}");
        var variables = new Dictionary<string, string>(StringComparer.Ordinal) { ["name"] = null! };

        Assert.Throws<ArgumentException>(() => template.Render(variables));
    }

    [Fact]
    public void FewShotAddsExampleTurnsToTheSameZeroShotTask()
    {
        var few = Scenario("few-shot-prompting").Messages;
        var zero = Scenario("zero-shot-prompting").Messages;

        Assert.Equal(new[] { MessageRole.System, MessageRole.User, MessageRole.Assistant, MessageRole.User, MessageRole.Assistant, MessageRole.User },
            few.Select(message => message.Role));
        Assert.Equal(new[] { MessageRole.System, MessageRole.User }, zero.Select(message => message.Role));
        Assert.Equal(zero[0], few[0]);
        Assert.Equal(zero[^1], few[^1]);
        Assert.Equal("billing", few[2].Text);
        Assert.Equal("technical", few[4].Text);
    }

    [Fact]
    public void UntrustedTextRemainsInUserDataAndStructuredInstructionsKeepTheirOrder()
    {
        var system = Scenario("system-prompt-separation").Messages;
        var context = Scenario("context-injection").Messages;
        var sections = Scenario("structured-instructions").Messages[0].Text;

        Assert.Equal(MessageRole.System, system[0].Role);
        Assert.Equal(MessageRole.User, system[1].Role);
        Assert.DoesNotContain("BLUE", system[0].Text, StringComparison.Ordinal);
        using var ticket = JsonDocument.Parse(system[1].Text);
        Assert.Contains("BLUE", ticket.RootElement.GetProperty("ticket").GetString(), StringComparison.Ordinal);
        using var injected = JsonDocument.Parse(context[1].Text);
        Assert.Equal("Tuesday at 14:00 UTC", injected.RootElement.GetProperty("context").GetProperty("nextReview").GetString());
        Assert.True(sections.IndexOf("## Task", StringComparison.Ordinal) < sections.IndexOf("## Rules", StringComparison.Ordinal));
        Assert.True(sections.IndexOf("## Rules", StringComparison.Ordinal) < sections.IndexOf("## Output", StringComparison.Ordinal));
    }

    [Fact]
    public void EffectiveFingerprintChangesWithOrderedRolesContentRevisionAndResponseFormat()
    {
        var prompt = Scenario("prompt-versioning").InitialPrompt;
        var same = prompt with { Messages = prompt.Messages.ToArray() };
        Assert.Equal("v2", prompt.Revision);
        Assert.Contains("exactly one lowercase label", prompt.Messages[0].Text, StringComparison.Ordinal);
        Assert.Equal(prompt.Fingerprint(), same.Fingerprint());
        Assert.NotEqual(prompt.Fingerprint(), (prompt with { Revision = "v3" }).Fingerprint());
        Assert.NotEqual(prompt.Fingerprint(), (prompt with { Messages = prompt.Messages.Reverse().ToArray() }).Fingerprint());
        Assert.NotEqual(prompt.Fingerprint(), (prompt with { OutputFormat = new ChatOutputFormat.JsonObject() }).Fingerprint());
    }

    [Fact]
    public void CombinedToolAndStructuredPromptsFingerprintTheOutputFormat()
    {
        var prompt = Scenario("basic-tool-calling").InitialPrompt;
        using var schema = JsonDocument.Parse("""{"type":"object"}""");
        var json = prompt with { OutputFormat = new ChatOutputFormat.JsonObject() };
        var structured = prompt with { OutputFormat = new ChatOutputFormat.JsonSchema("fixture_schema", schema.RootElement) };

        Assert.NotEmpty(prompt.Tools!.Functions);
        Assert.NotEqual(prompt.Fingerprint(), json.Fingerprint());
        Assert.NotEqual(json.Fingerprint(), structured.Fingerprint());
    }

    private static PatternScenario Scenario(string id) => Assert.Single(PatternDemos.Scenarios, scenario => scenario.PatternId == id);
}
