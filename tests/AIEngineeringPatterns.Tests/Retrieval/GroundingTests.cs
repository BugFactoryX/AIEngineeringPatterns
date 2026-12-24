namespace AIEngineeringPatterns.Tests.Retrieval;

public sealed class GroundingTests
{
    private static readonly RunConfiguration Offline = new(ExecutionMode.Offline, ModelProfile.Offline(), RunLimits.Default);
    private static readonly RagCorpus Corpus = ReadCorpus(RagFixture.Visitor);
    private static readonly RagPipeline Pipeline = new(new DeterministicEmbeddingProvider());

    [Fact]
    public void ContextAssemblyEnforcesUtf8AndDeclaredContextWindowBudgets()
    {
        var matches = Pipeline.Search(Corpus, "Harbor stock", new RagSearchOptions(Topic: RagTopic.Equipment), CancellationToken.None);
        var full = RagGrounding.Assemble(Corpus, matches, RagGrounding.DefaultContextBytes, Offline, CancellationToken.None);
        var restricted = RagGrounding.Assemble(Corpus, matches, full.ContextUtf8Bytes - 1, Offline, CancellationToken.None);
        var profile = ModelProfile.Live(ProviderKind.Ollama, "fixture", LiveChatProfile.Json,
            contextWindowTokens: full.EstimatedInputTokens + Offline.Limits.MaxOutputTokens - 1);
        var restrictedWindow = RagGrounding.Assemble(Corpus, matches, RagGrounding.DefaultContextBytes,
            Offline with { Profile = profile }, CancellationToken.None);
        var exhausted = RagGrounding.Assemble(Corpus, matches, 1, Offline, CancellationToken.None);

        Assert.Equal(RagContextStatus.Ready, full.Status);
        Assert.Equal(2, full.Input!.Facts.Count);
        Assert.Single(restricted.Input!.Facts);
        Assert.Single(restrictedWindow.Input!.Facts);
        Assert.InRange(restricted.ContextUtf8Bytes, 1, full.ContextUtf8Bytes - 1);
        Assert.InRange(restrictedWindow.EstimatedInputTokens, 1, full.EstimatedInputTokens - 1);
        Assert.Equal(RagContextStatus.BudgetExhausted, exhausted.Status);
        Assert.Null(exhausted.Prompt);
    }

    [Fact]
    public void SearchOnlyAndConflictingSourcesCannotProduceAnAnswerPrompt()
    {
        var bulletin = Search(Corpus, RagTopic.Notices);
        var curator = ReadCorpus(new RagScope(RagWorkspace.Catalog, RagReader.Curator));
        var conflicting = Search(curator, RagTopic.Equipment);

        var withoutFacts = RagGrounding.Assemble(Corpus, bulletin, RagGrounding.DefaultContextBytes, Offline, CancellationToken.None);
        var withConflicts = RagGrounding.Assemble(curator, conflicting, RagGrounding.DefaultContextBytes, Offline, CancellationToken.None);

        Assert.Contains(bulletin.Ranked, result => result.Chunk.DocumentId == "harbor-bulletin");
        Assert.Equal(RagContextStatus.NoSupportedFacts, withoutFacts.Status);
        Assert.Null(withoutFacts.Prompt);
        Assert.Equal(RagContextStatus.ConflictingFacts, withConflicts.Status);
        Assert.Null(withConflicts.Prompt);
    }

    [Fact]
    public void ASearchFromAnotherScopeCannotGroundAnAnswerEvenWhenDocumentIdsMatch()
    {
        var source = RagFixture.Sources.First(document => document.Id == "harbor-stock");
        var partnerSource = source with
        {
            Workspace = RagWorkspace.Partner,
            Markdown = source.Markdown.Replace("Stock units: 12", "Stock units: 97", StringComparison.Ordinal)
        };
        RagSource[] sources = [source, partnerSource];
        var visitor = DocumentIngestion.Ingest(sources, RagFixture.Visitor, DocumentIngestion.DefaultChunkCharacters, CancellationToken.None);
        var partner = DocumentIngestion.Ingest(sources, new RagScope(RagWorkspace.Partner, RagReader.Visitor),
            DocumentIngestion.DefaultChunkCharacters, CancellationToken.None);
        var partnerSearch = Search(partner, RagTopic.Equipment);

        Assert.Equal(visitor.Documents[0].Id, partner.Documents[0].Id);
        Assert.Contains(partnerSearch.TopHits, hit => hit.Chunk.Facts.Any(fact => fact.Value == 97));
        Assert.Throws<ArgumentException>(() => RagGrounding.Assemble(visitor, partnerSearch,
            RagGrounding.DefaultContextBytes, Offline, CancellationToken.None));
        var changed = DocumentIngestion.Ingest([source with { Markdown = partnerSource.Markdown }], RagFixture.Visitor,
            DocumentIngestion.DefaultChunkCharacters, CancellationToken.None);
        Assert.Throws<ArgumentException>(() => RagGrounding.Assemble(visitor, Search(changed, RagTopic.Equipment),
            RagGrounding.DefaultContextBytes, Offline, CancellationToken.None));
    }

    [Fact]
    public void OnlyTheAuthorizedProjectedFactsReachTheFixtureAndTheAnswerNamesARealLine()
    {
        var search = Search(Corpus, null);
        var context = RagGrounding.Assemble(Corpus, search, RagGrounding.DefaultContextBytes, Offline, CancellationToken.None);
        var prompt = Assert.IsType<PatternPrompt>(context.Prompt);

        Assert.Equal([MessageRole.System, MessageRole.User], prompt.Messages.Select(message => message.Role));
        Assert.DoesNotContain("BLUE", prompt.Messages[1].Text, StringComparison.Ordinal);
        Assert.DoesNotContain("999", prompt.Messages[1].Text, StringComparison.Ordinal);
        Assert.DoesNotContain("partner-stock", prompt.Messages[1].Text, StringComparison.Ordinal);
        Assert.All(context.Input!.Facts, fact => Assert.Equal(12, fact.Value));
        var checkedAnswer = RagGrounding.Validate("""{"citation":"harbor-stock:1","value":12}""", context);
        Assert.Equal(CitationStatus.Accepted, checkedAnswer.Status);
        Assert.Equal(4, checkedAnswer.Citation!.FactLine);
        Assert.Equal("Harbor kit stock is 12 units [harbor-stock:1].",
            RagGrounding.Answer(context.Input, checkedAnswer.Citation, checkedAnswer.Value!.Value));
    }

    [Theory]
    [InlineData("""{"citation":"absent:9","value":12}""", nameof(CitationStatus.UnknownCitation))]
    [InlineData("""{"citation":"harbor-stock:1","value":999}""", nameof(CitationStatus.UnsupportedValue))]
    [InlineData("""{"citation":"partner-stock:1","value":97}""", nameof(CitationStatus.UnknownCitation))]
    [InlineData("""{"citation":"harbor-stock:1","citation":"absent:9","value":12}""", nameof(CitationStatus.InvalidShape))]
    [InlineData("""{"citation":"harbor-stock:1","value":"12"}""", nameof(CitationStatus.InvalidShape))]
    [InlineData("""{"citation":"\uD800","value":12}""", nameof(CitationStatus.InvalidShape))]
    [InlineData("plain text instead of JSON", nameof(CitationStatus.InvalidShape))]
    public void CitationGateRejectsMalformedOrUnsupportedModelReplies(string reply, string status)
    {
        var context = RagGrounding.Assemble(Corpus, Search(Corpus, null), RagGrounding.DefaultContextBytes, Offline, CancellationToken.None);

        var result = RagGrounding.Validate(reply, context);

        Assert.Equal(Enum.Parse<CitationStatus>(status), result.Status);
        Assert.Null(result.Citation);
        Assert.Null(result.Value);
    }

    private static RagCorpus ReadCorpus(RagScope scope) =>
        DocumentIngestion.Ingest(RagFixture.Sources, scope, DocumentIngestion.DefaultChunkCharacters, CancellationToken.None);

    private static RagSearchResult Search(RagCorpus corpus, RagTopic? topic) =>
        Pipeline.Search(corpus, "Harbor stock", new RagSearchOptions(Topic: topic, TopK: 10), CancellationToken.None);
}
