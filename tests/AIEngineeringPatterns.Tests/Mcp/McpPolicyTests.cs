namespace AIEngineeringPatterns.Tests.Mcp;

[Collection(LocalHostCollection.Name)]
public sealed class McpPolicyTests
{
    [Fact]
    public async Task LocalHostIgnoresUnrelatedConfiguredListeners()
    {
        const string key = "Kestrel__Endpoints__Other__Url";
        var prior = Environment.GetEnvironmentVariable(key);
        Environment.SetEnvironmentVariable(key, "http://127.0.0.1:0");
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            await using var host = await LocalMcpHttpHost.OpenAsync(McpPeer.Catalog, timeout.Token);
            var target = new McpTarget(McpPeer.Catalog, McpTransport.StreamableHttp, McpRevision.Discover);
            await using var session = await LocalMcpSession.ConnectHttpAsync(host, target, McpAccess.Browse, timeout.Token);

            Assert.Equal("127.0.0.1", host.Endpoint.Host);
            Assert.Single(await session.ListToolsAsync(timeout.Token));
        }
        finally
        {
            Environment.SetEnvironmentVariable(key, prior);
        }
    }

    [Theory]
    [InlineData(RunProblemCode.McpProtocolError, McpErrorCode.MethodNotFound, 0, false)]
    [InlineData(RunProblemCode.McpAuthorizationFailed, null, 0, false)]
    [InlineData(RunProblemCode.McpAuthorizationFailed, LocalMcpErrors.ScopeDenied, 1, false)]
    [InlineData(RunProblemCode.McpAuthorizationFailed, LocalMcpErrors.ScopeDenied, 0, true)]
    public void OnlyAnExplicitServerScopeDenialWithNoDispatchCountsAsAuthorizationEvidence(
        RunProblemCode code, McpErrorCode? protocol, int reads, bool expected) =>
        Assert.Equal(expected, McpLessons.IsServerScopeDenial(new LocalMcpException(code, "fixture", protocol), reads));

    [Theory]
    [InlineData("""{"sku":"KIT-1042","name":"Starter kit","sellable":"12","relatedSku":null}""")]
    [InlineData("""{"sku":"KIT-2084","name":"Starter kit","sellable":12,"relatedSku":null}""")]
    [InlineData("""{"sku":"KIT-1042","name":"Starter kit","sellable":12}""")]
    [InlineData("""{"sku":"KIT-2084","sku":"KIT-1042","name":"Starter kit","sellable":12,"relatedSku":null}""")]
    [InlineData("""{"sku":"KIT-1042","name":"\uD800","sellable":12,"relatedSku":null}""")]
    public void ClientRejectsMalformedOrUnassociatedStructuredLookupResults(string json)
    {
        using var document = JsonDocument.Parse(json);
        var reply = new CallToolResult { StructuredContent = document.RootElement, Content = [] };

        var outcome = Assert.Throws<LocalMcpException>(() =>
            LocalMcpSession.ValidateLookupResult(reply, SyntheticInventory.CreateLookup(), "KIT-1042"));

        Assert.Equal(RunProblemCode.InvalidToolResult, outcome.Code);
    }

    [Fact]
    public void DiscoveryRequiresTheRegisteredLookupAndBothSchemas()
    {
        var lookup = SyntheticInventory.CreateLookup();
        var offer = new Tool
        {
            Name = lookup.Definition.Signature.Name,
            InputSchema = lookup.Definition.Signature.InputSchema,
            OutputSchema = lookup.Definition.OutputSchema
        };
        var wrongSchema = new Tool
        {
            Name = offer.Name,
            InputSchema = offer.InputSchema,
            OutputSchema = JsonSerializer.SerializeToElement(new { type = "object" })
        };

        Assert.Same(offer, LocalMcpSession.ValidateLookupOffer([offer], lookup));
        Assert.Equal(RunProblemCode.McpProtocolError,
            Assert.Throws<LocalMcpException>(() => LocalMcpSession.ValidateLookupOffer([offer, offer], lookup)).Code);
        Assert.Equal(RunProblemCode.McpProtocolError,
            Assert.Throws<LocalMcpException>(() => LocalMcpSession.ValidateLookupOffer([wrongSchema], lookup)).Code);
    }

    [Fact]
    public void ClientRejectsOversizedLookupResultsAndToolErrorContent()
    {
        var data = JsonSerializer.SerializeToElement(new { sku = "KIT-1042", name = new string('a', 2500), sellable = 12, relatedSku = (string?)null });
        var large = new CallToolResult { StructuredContent = data, Content = [] };
        var failed = new CallToolResult { Content = [new TextContentBlock { Text = "fixture error" }], IsError = true };
        var definition = SyntheticInventory.CreateLookup();

        Assert.Equal(RunProblemCode.InvalidToolResult,
            Assert.Throws<LocalMcpException>(() => LocalMcpSession.ValidateLookupResult(large, definition, "KIT-1042")).Code);
        Assert.Equal(RunProblemCode.InvalidToolResult,
            Assert.Throws<LocalMcpException>(() => LocalMcpSession.ValidateLookupResult(failed, definition, "KIT-1042")).Code);
    }
}
