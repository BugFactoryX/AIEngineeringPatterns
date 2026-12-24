namespace AIEngineeringPatterns.Patterns.Retrieval;

internal enum RagSearchMode { Keyword, Vector, Hybrid }

internal sealed record RagSearchOptions(RagSearchMode Mode = RagSearchMode.Hybrid, RagTopic? Topic = null,
    bool Rewrite = false, bool Expand = false, bool Rerank = true, bool Contextual = false, int TopK = 3);

internal sealed record RagHit(RagChunk Chunk, double KeywordScore, double Similarity, double FusionScore, double? RerankScore = null);

internal sealed record RetrievalMetrics(int IndexedChunks, int CandidateChunks, double IndexPreparationMilliseconds,
    double EmbeddingMilliseconds, double KeywordMilliseconds, double VectorMilliseconds, double RankingMilliseconds, double RerankMilliseconds);

internal sealed record RagSearchResult(RagQuery Query, RagSearchOptions Options, IReadOnlyList<double> QueryEmbedding,
    VectorEntry? ExampleEmbedding, IReadOnlyList<string> IndexedDocuments, IReadOnlyList<RagHit> BeforeRerank,
    IReadOnlyList<RagHit> Ranked, RetrievalMetrics Metrics, string CorpusFingerprint, RagScope Scope)
{
    internal IEnumerable<RagHit> TopHits => Ranked.Take(Options.TopK);
}

internal sealed class RagPipeline(IEmbeddingProvider embeddings)
{
    internal const string Revision = "bm25-cosine-rrf-v1";
    private const int FusionRankBias = 60;
    private const int MaxTopK = 10;
    private const int SubjectWeight = 2;
    private const int FactWeight = 4;

    internal RagSearchResult Search(RagCorpus corpus, string question, RagSearchOptions options, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!Enum.IsDefined(options.Mode) || (options.Topic is { } topic && !Enum.IsDefined(topic)) || options.TopK is < 1 or > MaxTopK)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "Choose a known retrieval profile and bounded top K.");
        }

        var query = RagQuery.Process(question, options.Rewrite, options.Expand);
        var indexStart = Stopwatch.GetTimestamp();
        var candidates = corpus.Chunks.Where(chunk => options.Topic is null || chunk.Topic == options.Topic).ToArray();
        var documents = corpus.Documents.ToDictionary(document => document.Id, StringComparer.Ordinal);
        var keywordEntries = new List<KeywordEntry>(candidates.Length);
        var inputs = new List<IndexInput>(candidates.Length);
        foreach (var chunk in candidates)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var searchText = options.Contextual
                ? $"{documents[chunk.DocumentId].Title}\n{chunk.Heading}\n{RagVocabulary.SubjectName(chunk.Subject)}\n{chunk.Text}"
                : chunk.Text;
            keywordEntries.Add(new KeywordEntry(chunk.Id, RagVocabulary.Terms(searchText)));
            inputs.Add(new IndexInput(chunk.Id, searchText));
        }

        var indexTime = Stopwatch.GetElapsedTime(indexStart);
        var embeddingStart = Stopwatch.GetTimestamp();
        var queryEmbedding = embeddings.Embed(string.Join(' ', query.SearchTerms), cancellationToken);
        var vectorEntries = inputs.Select(input => new VectorEntry(input.ChunkId, embeddings.Embed(input.Text, cancellationToken))).ToArray();
        var embeddingTime = Stopwatch.GetElapsedTime(embeddingStart).TotalMilliseconds;
        indexStart = Stopwatch.GetTimestamp();
        IVectorStore store = new InMemoryVectorStore(vectorEntries);
        indexTime += Stopwatch.GetElapsedTime(indexStart);
        var vectorStart = Stopwatch.GetTimestamp();
        var semantic = store.Search(queryEmbedding, cancellationToken);
        var vectorTime = Stopwatch.GetElapsedTime(vectorStart).TotalMilliseconds;
        var keywordStart = Stopwatch.GetTimestamp();
        var lexical = KeywordSearch.Rank(keywordEntries, query.SearchTerms, cancellationToken);
        var keywordTime = Stopwatch.GetElapsedTime(keywordStart).TotalMilliseconds;
        var rankingStart = Stopwatch.GetTimestamp();
        var before = Fuse(candidates, lexical, semantic, options.Mode);
        var rankingTime = Stopwatch.GetElapsedTime(rankingStart).TotalMilliseconds;
        var rerankStart = Stopwatch.GetTimestamp();
        var ranked = options.Rerank ? Rerank(before, query, cancellationToken) : before;
        var rerankTime = options.Rerank ? Stopwatch.GetElapsedTime(rerankStart).TotalMilliseconds : 0;
        var first = ranked.FirstOrDefault();
        var example = first is null ? null : vectorEntries.First(entry => entry.ChunkId == first.Chunk.Id);
        var indexedDocuments = candidates.Select(chunk => chunk.DocumentId).Distinct(StringComparer.Ordinal).ToArray();
        return new RagSearchResult(query, options, queryEmbedding, example, indexedDocuments, before, ranked,
            new RetrievalMetrics(candidates.Length, before.Count, indexTime.TotalMilliseconds, embeddingTime, keywordTime,
                vectorTime, rankingTime, rerankTime), corpus.Fingerprint, corpus.Scope);
    }

    private static IReadOnlyList<RagHit> Fuse(IReadOnlyList<RagChunk> candidates, IReadOnlyList<KeywordMatch> lexical,
        IReadOnlyList<VectorMatch> semantic, RagSearchMode mode)
    {
        var lexicalScores = lexical.Select((match, index) => new RankedScore(match.ChunkId, match.Score, index + 1))
            .ToDictionary(score => score.ChunkId, StringComparer.Ordinal);
        var semanticScores = semantic.Select((match, index) => new RankedScore(match.ChunkId, match.Similarity, index + 1))
            .ToDictionary(score => score.ChunkId, StringComparer.Ordinal);
        var hits = new List<RagHit>();
        foreach (var chunk in candidates)
        {
            var keyword = lexicalScores.GetValueOrDefault(chunk.Id);
            var vector = semanticScores.GetValueOrDefault(chunk.Id);
            var fusion = RankContribution(keyword) + RankContribution(vector);
            var isCandidate = mode switch
            {
                RagSearchMode.Keyword => keyword is not null,
                RagSearchMode.Vector => vector is not null,
                _ => fusion > 0
            };
            if (isCandidate)
            {
                hits.Add(new RagHit(chunk, keyword?.Score ?? 0, vector?.Score ?? 0, fusion));
            }
        }

        return hits.OrderByDescending(hit => mode switch
        {
            RagSearchMode.Keyword => hit.KeywordScore,
            RagSearchMode.Vector => hit.Similarity,
            _ => hit.FusionScore
        }).ThenBy(hit => hit.Chunk.Id, StringComparer.Ordinal).ToArray();
    }

    private static double RankContribution(RankedScore? score) => score is null ? 0 : 1d / (FusionRankBias + score.Rank);

    private static IReadOnlyList<RagHit> Rerank(IReadOnlyList<RagHit> hits, RagQuery query, CancellationToken cancellationToken)
    {
        var reranked = new List<RagHit>(hits.Count);
        foreach (var hit in hits)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var subject = hit.Chunk.Subject == query.Subject ? SubjectWeight : 0;
            var evidence = hit.Chunk.Facts.Any(fact => fact.Field == query.Field) ? FactWeight : 0;
            reranked.Add(hit with { RerankScore = subject + evidence });
        }

        // LINQ's stable ordering keeps retrieval order when the deterministic signals tie.
        return reranked.OrderByDescending(hit => hit.RerankScore).ToArray();
    }

    private sealed record RankedScore(string ChunkId, double Score, int Rank);

    private sealed record IndexInput(string ChunkId, string Text);
}
