namespace AIEngineeringPatterns.Patterns.Retrieval;

internal sealed record RetrievalScores(double? Precision, double? Recall, double PrecisionAtK, double? RecallAtK, double? ReciprocalRank);

internal sealed record RetrievalCaseResult(string CaseId, string Question, string[] RelevantDocuments, string[] RetrievedDocuments,
    string[] TopChunkIds, RetrievalScores Scores, bool? MetadataFilterCorrect, RagContextStatus ContextStatus);

internal sealed record RetrievalModeEvaluation(RagSearchMode Mode, IReadOnlyList<RetrievalCaseResult> Cases,
    double? RetrievalPrecision, double? RetrievalRecall, double PrecisionAtK, double? RecallAtK, double? MeanReciprocalRank,
    double MetadataFilteringAccuracy);

internal sealed record CitationCaseResult(string CaseId, CitationStatus Expected, CitationStatus Observed, bool Correct);

internal sealed record RagEvaluationResult(string DatasetRevision, string DatasetFingerprint, int K,
    IReadOnlyList<RetrievalModeEvaluation> Retrieval, IReadOnlyList<CitationCaseResult> CitationCases, double CitationCorrectness,
    bool EmptyResultHandled, bool InvalidDocumentRejected, bool ScopeIsolated, bool SearchOnlyDocumentExcludedFromContext,
    double ElapsedMilliseconds);

internal static class RagEvaluation
{
    internal const string Revision = "inventory-relevance-v1";
    private const int K = 3;
    private const string HarborQuery = "Harbor stock";

    private static readonly RelevanceCase[] Relevance =
    [
        new("harbor-stock", HarborQuery, ["harbor-card", "harbor-stock"]),
        new("trail-dispatch", "Trail dispatch", ["trail-dispatch"]),
        new("quay-temperature", "Quay temperature", ["harbor-stock"]),
        new("service-filter", "Repair opening hour", ["repair-desk"], RagTopic.Service, ["repair-desk"]),
        new("equipment-filter", HarborQuery, ["harbor-card", "harbor-stock"], RagTopic.Equipment,
            ["harbor-card", "harbor-dispatch", "harbor-stock", "trail-dispatch", "trail-stock"]),
        new("empty", "Calcium meteor orbit", []),
        new("search-only", HarborQuery, [], RagTopic.Notices, ["harbor-bulletin"])
    ];

    private static readonly CitationCase[] CitationFixtures =
    [
        new("known-source-and-value", """{"citation":"harbor-stock:1","value":12}""", CitationStatus.Accepted),
        new("unknown-source", """{"citation":"missing:1","value":12}""", CitationStatus.UnknownCitation),
        new("different-workspace", """{"citation":"partner-stock:1","value":97}""", CitationStatus.UnknownCitation),
        new("unselected-authorized-source", """{"citation":"trail-stock:1","value":5}""", CitationStatus.UnknownCitation),
        new("unsupported-value", """{"citation":"harbor-stock:1","value":999}""", CitationStatus.UnsupportedValue),
        new("missing-citation", """{"value":12}""", CitationStatus.InvalidShape),
        new("unexpected-output-field", """{"citation":"harbor-stock:1","value":12,"note":"extra"}""", CitationStatus.InvalidShape)
    ];

    private static readonly string Fingerprint = Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(
        new DatasetManifest(Revision, K, Relevance, CitationFixtures))));

    internal static RagEvaluationResult Evaluate(RagCorpus corpus, RagPipeline pipeline, RunConfiguration configuration,
        CancellationToken cancellationToken)
    {
        var started = Stopwatch.GetTimestamp();
        var results = new List<RetrievalModeEvaluation>();
        foreach (var mode in Enum.GetValues<RagSearchMode>())
        {
            var cases = new List<RetrievalCaseResult>(Relevance.Length);
            foreach (var fixture in Relevance)
            {
                var search = pipeline.Search(corpus, fixture.Question,
                    new RagSearchOptions(mode, Topic: fixture.Topic, Rerank: false, TopK: K), cancellationToken);
                var ranked = search.Ranked.Select(hit => hit.Chunk.DocumentId).ToArray();
                var documents = ranked.Distinct(StringComparer.Ordinal).ToArray();
                var scores = Score(ranked, fixture.RelevantDocuments, K);
                var filter = fixture.IndexedDocuments is { } allowlisted
                    ? SameDocuments(search.IndexedDocuments, allowlisted) : (bool?)null;
                var context = RagGrounding.Assemble(corpus, search, RagGrounding.DefaultContextBytes, configuration, cancellationToken);
                cases.Add(new RetrievalCaseResult(fixture.Id, fixture.Question, fixture.RelevantDocuments, documents,
                    search.TopHits.Select(hit => hit.Chunk.Id).ToArray(), scores, filter, context.Status));
            }

            var filtered = cases.Where(item => item.MetadataFilterCorrect is not null).ToArray();
            results.Add(new RetrievalModeEvaluation(mode, cases.AsReadOnly(), cases.Average(item => item.Scores.Precision),
                cases.Average(item => item.Scores.Recall), cases.Average(item => item.Scores.PrecisionAtK),
                cases.Average(item => item.Scores.RecallAtK), cases.Average(item => item.Scores.ReciprocalRank),
                (double)filtered.Count(item => item.MetadataFilterCorrect == true) / filtered.Length));
        }

        var citationSearch = pipeline.Search(corpus, HarborQuery, new RagSearchOptions(Topic: RagTopic.Equipment), cancellationToken);
        var citationContext = RagGrounding.Assemble(corpus, citationSearch, RagGrounding.DefaultContextBytes, configuration, cancellationToken);
        var citationCases = new List<CitationCaseResult>(CitationFixtures.Length);
        foreach (var fixture in CitationFixtures)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var observed = RagGrounding.Validate(fixture.Reply, citationContext).Status;
            citationCases.Add(new CitationCaseResult(fixture.Id, fixture.Expected, observed, observed == fixture.Expected));
        }

        var invalidDocumentRejected = corpus.Issues.Contains(new RagDocumentIssue("invalid-sheet", RagDocumentError.InvalidFact)) &&
            corpus.Chunks.All(chunk => chunk.DocumentId != "invalid-sheet");
        var scopeIsolated = corpus.Documents.All(document => document.Id is not ("owner-stock" or "partner-stock"));
        var emptyHandled = results.All(mode => mode.Cases.Any(item => item.CaseId == "empty" &&
            item.ContextStatus == RagContextStatus.NoHits && item.RetrievedDocuments.Length == 0));
        var untrustedExcluded = results.All(mode => mode.Cases.Any(item => item.CaseId == "search-only" &&
            item.RetrievedDocuments.Contains("harbor-bulletin") && item.ContextStatus == RagContextStatus.NoSupportedFacts));
        return new RagEvaluationResult(Revision, Fingerprint, K, results.AsReadOnly(), citationCases.AsReadOnly(),
            (double)citationCases.Count(item => item.Correct) / citationCases.Count, emptyHandled, invalidDocumentRejected, scopeIsolated,
            untrustedExcluded, Stopwatch.GetElapsedTime(started).TotalMilliseconds);
    }

    internal static RetrievalScores Score(IReadOnlyList<string> ranked, IReadOnlyList<string> relevant, int k)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(k);
        var retrieved = ranked.Distinct(StringComparer.Ordinal).ToArray();
        var gold = new HashSet<string>(relevant, StringComparer.Ordinal);
        var correct = retrieved.Count(gold.Contains);
        var correctAtK = ranked.Take(k).Distinct(StringComparer.Ordinal).Count(gold.Contains);
        var firstRank = ranked.TakeWhile(document => !gold.Contains(document)).Count() + 1;
        return new RetrievalScores(retrieved.Length == 0 ? null : (double)correct / retrieved.Length,
            gold.Count == 0 ? null : (double)correct / gold.Count, (double)correctAtK / k,
            gold.Count == 0 ? null : (double)correctAtK / gold.Count,
            gold.Count == 0 ? null : firstRank > ranked.Count ? 0 : 1d / firstRank);
    }

    private static bool SameDocuments(IReadOnlyList<string> observed, IReadOnlyList<string> expected) => observed.Count == expected.Count &&
        observed.All(document => expected.Contains(document, StringComparer.Ordinal));

    private sealed record RelevanceCase(string Id, string Question, string[] RelevantDocuments, RagTopic? Topic = null,
        string[]? IndexedDocuments = null);

    private sealed record CitationCase(string Id, string Reply, CitationStatus Expected);

    private sealed record DatasetManifest(string Revision, int K, IReadOnlyList<RelevanceCase> Relevance, IReadOnlyList<CitationCase> Citations);
}
