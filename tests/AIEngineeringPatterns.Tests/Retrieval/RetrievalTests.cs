namespace AIEngineeringPatterns.Tests.Retrieval;

public sealed class RetrievalTests
{
    private static readonly RagCorpus Corpus = DocumentIngestion.Ingest(RagFixture.Sources, RagFixture.Visitor,
        DocumentIngestion.DefaultChunkCharacters, CancellationToken.None);
    private static readonly RagPipeline Pipeline = new(new DeterministicEmbeddingProvider());

    [Fact]
    public void CosineSearchHandlesMagnitudeAndStableTies()
    {
        var store = new InMemoryVectorStore(
        [
            new("b", [2, 0]),
            new("a", [double.MaxValue, 0]),
            new("diagonal", [1, 1]),
            new("opposite", [-1, 0]),
            new("zero", [0, 0])
        ]);

        var hits = store.Search([double.MaxValue, 0], CancellationToken.None);

        Assert.Equal(["a", "b", "diagonal"], hits.Select(hit => hit.ChunkId));
        Assert.Equal(1d, hits[0].Similarity);
        Assert.Equal(Math.Sqrt(0.5), hits[2].Similarity, 12);
        Assert.Empty(store.Search([0, 0], CancellationToken.None));
        Assert.Throws<ArgumentException>(() => store.Search([1], CancellationToken.None));
        Assert.Throws<ArgumentException>(() => store.Search([double.NaN, 0], CancellationToken.None));
    }

    [Fact]
    public void FixtureAliasesMatchConceptsWithoutAnExactTermMatch()
    {
        var query = "Quay supply";
        var embeddings = new DeterministicEmbeddingProvider();
        var lexical = Pipeline.Search(Corpus, query, new RagSearchOptions(RagSearchMode.Keyword), CancellationToken.None);
        var vector = Pipeline.Search(Corpus, query, new RagSearchOptions(RagSearchMode.Vector), CancellationToken.None);

        Assert.Empty(lexical.Ranked);
        Assert.Equal(embeddings.Embed("Harbor stock", CancellationToken.None), vector.QueryEmbedding);
        Assert.Contains(vector.TopHits, match => match.Chunk.DocumentId == "harbor-stock" &&
            match.Similarity > 0.99 && match.KeywordScore == 0);
    }

    [Fact]
    public void HybridScoreUsesBothRankPositions()
    {
        const string question = "Harbor storage";
        var keyword = Pipeline.Search(Corpus, question, new RagSearchOptions(RagSearchMode.Keyword, Rerank: false), CancellationToken.None);
        var vector = Pipeline.Search(Corpus, question, new RagSearchOptions(RagSearchMode.Vector, Rerank: false), CancellationToken.None);
        var hybrid = Pipeline.Search(Corpus, question, new RagSearchOptions(RagSearchMode.Hybrid, Rerank: false), CancellationToken.None);
        const string storage = "harbor-stock:3";
        var keywordRank = Array.FindIndex(keyword.Ranked.ToArray(), hit => hit.Chunk.Id == storage) + 1;
        var vectorRank = Array.FindIndex(vector.Ranked.ToArray(), hit => hit.Chunk.Id == storage) + 1;

        Assert.True(keywordRank > 0 && vectorRank > 0);
        var fused = Assert.Single(hybrid.Ranked, hit => hit.Chunk.Id == storage);
        Assert.Equal(1d / (60 + keywordRank) + 1d / (60 + vectorRank), fused.FusionScore, 12);
        Assert.Equal(hybrid.Ranked.Count, hybrid.Ranked.Select(hit => hit.Chunk.Id).Distinct().Count());
    }

    [Fact]
    public void MetadataFilterConstrainsBothIndexesBeforeTheyScore()
    {
        var search = Pipeline.Search(Corpus, "Harbor stock", new RagSearchOptions(Topic: RagTopic.Equipment), CancellationToken.None);

        Assert.Equal(["harbor-card", "harbor-dispatch", "harbor-stock", "trail-dispatch", "trail-stock"], search.IndexedDocuments);
        Assert.Equal(8, search.Metrics.IndexedChunks);
        Assert.NotEmpty(search.BeforeRerank);
        Assert.All(search.BeforeRerank, hit => Assert.Equal(RagTopic.Equipment, hit.Chunk.Topic));
        Assert.Contains(search.TopHits, hit => hit.Chunk.DocumentId == "harbor-stock" &&
            hit.Chunk.Facts.Any(fact => fact is { Field: RagField.StockUnits, Value: 12 }));
    }

    [Fact]
    public void QueryRewritingAndExpansionChangeRealKeywordRetrieval()
    {
        var keyword = new RagSearchOptions(RagSearchMode.Keyword);
        var shorthand = Pipeline.Search(Corpus, "wkshp hrs", keyword, CancellationToken.None);
        var rewritten = Pipeline.Search(Corpus, "wkshp hrs", keyword with { Rewrite = true }, CancellationToken.None);
        var expanded = Pipeline.Search(Corpus, "Ridge shipping", keyword with { Expand = true }, CancellationToken.None);

        Assert.Empty(shorthand.Ranked);
        Assert.Equal("wkshp hrs", rewritten.Query.Normalized);
        Assert.Equal("repair opening", rewritten.Query.Rewritten);
        Assert.Equal("repair-desk", rewritten.Ranked[0].Chunk.DocumentId);
        Assert.Equal(["ridge", "shipping", "trail", "dispatch"], expanded.Query.SearchTerms);
        Assert.Equal(["trail", "dispatch"], expanded.Query.AddedTerms);
        Assert.Equal("trail-dispatch", expanded.Ranked[0].Chunk.DocumentId);
    }

    [Fact]
    public void RerankerMovesRelevantFactsAboveTheLexicalBulletin()
    {
        var search = Pipeline.Search(Corpus, "Harbor kit stock units stock count availability",
            new RagSearchOptions(RagSearchMode.Keyword), CancellationToken.None);

        Assert.Equal("harbor-bulletin", search.BeforeRerank[0].Chunk.DocumentId);
        Assert.Equal("harbor-stock", search.Ranked[0].Chunk.DocumentId);
        Assert.Equal(search.BeforeRerank.Select(hit => hit.Chunk.Id).Order(StringComparer.Ordinal),
            search.Ranked.Select(hit => hit.Chunk.Id).Order(StringComparer.Ordinal));
        Assert.True(search.Ranked[0].RerankScore > search.Ranked.Single(hit => hit.Chunk.Id == search.BeforeRerank[0].Chunk.Id).RerankScore);
    }

    [Fact]
    public void ContextualIndexChangesTheRankingForAChunkMissingItsSubject()
    {
        var keyword = new RagSearchOptions(RagSearchMode.Keyword, Rerank: false);
        var baseline = Pipeline.Search(Corpus, "Trail dispatch", keyword, CancellationToken.None);
        var contextual = Pipeline.Search(Corpus, "Trail dispatch", keyword with { Contextual = true }, CancellationToken.None);

        var body = Assert.Single(baseline.Ranked, hit => hit.Chunk.DocumentId == "trail-dispatch");
        var enriched = Assert.Single(contextual.Ranked, hit => hit.Chunk.DocumentId == "trail-dispatch");
        Assert.DoesNotContain("Trail", body.Chunk.Text, StringComparison.OrdinalIgnoreCase);
        Assert.True(enriched.KeywordScore > body.KeywordScore);
        Assert.Equal("trail-dispatch", contextual.Ranked[0].Chunk.DocumentId);
        Assert.False(baseline.Ranked.Select(hit => hit.Chunk.Id).SequenceEqual(contextual.Ranked.Select(hit => hit.Chunk.Id)));
    }
}
