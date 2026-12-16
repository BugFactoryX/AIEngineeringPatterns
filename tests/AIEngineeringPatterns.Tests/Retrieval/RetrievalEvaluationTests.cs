namespace AIEngineeringPatterns.Tests.Retrieval;

public sealed class RetrievalEvaluationTests
{
    [Fact]
    public void MetricsUseDocumentSetsAndTheFirstRelevantRank()
    {
        var scores = RagEvaluation.Score(["a", "missing", "a", "b"], ["b", "c", "b"], 2);

        Assert.Equal(1d / 3, scores.Precision!.Value, 12);
        Assert.Equal(0.5, scores.Recall!.Value, 12);
        Assert.Equal(0, scores.PrecisionAtK);
        Assert.Equal(0, scores.RecallAtK);
        Assert.Equal(0.25, scores.ReciprocalRank!.Value, 12);
    }

    [Fact]
    public void AtKDoesNotPullDocumentsIntoTheChunkWindowByDeduplicatingFirst()
    {
        var scores = RagEvaluation.Score(["a", "a", "a", "b"], ["b"], 3);

        Assert.Equal(1d, scores.Recall);
        Assert.Equal(0, scores.PrecisionAtK);
        Assert.Equal(0, scores.RecallAtK);
        Assert.Equal(0.25, scores.ReciprocalRank);
    }

    [Fact]
    public void EmptyRetrievalDistinguishesAMissFromAQueryWithoutGoldDocuments()
    {
        var miss = RagEvaluation.Score([], ["harbor-stock"], 3);
        var noGold = RagEvaluation.Score([], [], 3);

        Assert.Null(miss.Precision);
        Assert.Equal(0, miss.Recall);
        Assert.Equal(0, miss.ReciprocalRank);
        Assert.Null(noGold.Precision);
        Assert.Null(noGold.RecallAtK);
        Assert.Null(noGold.ReciprocalRank);
    }

    [Fact]
    public void PinnedDatasetMeasuresActualRankingsCitationChecksAndDataBoundaries()
    {
        var configuration = new RunConfiguration(ExecutionMode.Offline, ModelProfile.Offline(), RunLimits.Default);
        var corpus = DocumentIngestion.Ingest(RagFixture.Sources, RagFixture.Visitor, DocumentIngestion.DefaultChunkCharacters,
            CancellationToken.None);
        var measured = RagEvaluation.Evaluate(corpus, new RagPipeline(new DeterministicEmbeddingProvider()), configuration, CancellationToken.None);

        Assert.Equal("inventory-relevance-v1", measured.DatasetRevision);
        Assert.Equal(64, measured.DatasetFingerprint.Length);
        Assert.Equal(3, measured.K);
        Assert.Equal(Enum.GetValues<RagSearchMode>(), measured.Retrieval.Select(item => item.Mode));
        Assert.All(measured.Retrieval, mode =>
        {
            Assert.Equal(7, mode.Cases.Count);
            Assert.Equal(1d, mode.MetadataFilteringAccuracy);
            var actual = Assert.Single(mode.Cases, item => item.CaseId == "equipment-filter");
            Assert.True(actual.MetadataFilterCorrect);
            Assert.Contains("harbor-stock", actual.RetrievedDocuments);
            Assert.DoesNotContain("harbor-bulletin", actual.RetrievedDocuments);
        });
        Assert.True(measured.EmptyResultHandled);
        Assert.True(measured.InvalidDocumentRejected);
        Assert.True(measured.ScopeIsolated);
        Assert.True(measured.SearchOnlyDocumentExcludedFromContext);
        Assert.Equal(7, measured.CitationCases.Count);
        Assert.Equal(1d, measured.CitationCorrectness);
        Assert.All(measured.CitationCases, item => Assert.Equal(item.Expected, item.Observed));
    }
}
