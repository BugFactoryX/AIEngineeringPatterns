namespace AIEngineeringPatterns.Patterns.Retrieval;

internal sealed record RagMatch(string ChunkId, string DocumentId, RagTopic Topic, double KeywordScore, double Similarity,
    double FusionScore, double? RerankScore);

internal sealed record RagRetrievalEvidence(RagSearchOptions Profile, IReadOnlyList<string> IndexedDocuments,
    IReadOnlyList<RagMatch> BeforeRerank, IReadOnlyList<RagMatch> AfterRerank, IReadOnlyList<RagMatch> Matches,
    IReadOnlyList<RagMatch>? BodyOnlyOrder, RetrievalMetrics Metrics);

internal sealed record RagContextEvidence(RagContextStatus Status, int EligibleFacts, int ContextUtf8Bytes,
    int EstimatedInputTokens, RagModelInput? ModelInput, double ElapsedMilliseconds);

internal sealed record RagDocumentView(string Id, string Title, RagTopic Topic, RagSubject Subject, int Characters,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Markdown);

internal sealed record RagChunkView(string Id, string DocumentId, string Heading, int StartLine, int EndLine, int Characters,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Text);

internal sealed record RagEvidence(string CorpusFingerprint, string IngestionRevision, string EmbeddingRevision, string VectorStoreRevision,
    string RetrievalRevision, int ChunkCharacters, RagQuery Query, IReadOnlyList<RagDocumentView> Documents, IReadOnlyList<RagChunkView> Chunks,
    IReadOnlyList<RagDocumentIssue> IngestionIssues, double IngestionMilliseconds, IReadOnlyList<double> QueryEmbedding,
    VectorEntry? ExampleEmbedding, RagRetrievalEvidence Retrieval, RagContextEvidence Context, CitationCheck? Answer = null,
    RagEvaluationResult? Evaluation = null);

internal static class RagDemos
{
    private const int SmallChunkCharacters = 108;
    private const int SmallContextBytes = 128;
    private const string HarborStock = "How many Harbor kit stock units are available?";

    private static readonly Lesson[] Lessons =
    [
        new("basic-rag", "Ingest the inventory corpus and answer a question with a validated citation.", HarborStock, new()),
        new("semantic-search", "Retrieve concept aliases with a deterministic teaching embedding.", "Quay supply",
            new(RagSearchMode.Vector, Rerank: false)),
        new("vector-search", "Rank stored chunk vectors by actual cosine similarity.", "Trail stock",
            new(RagSearchMode.Vector, Rerank: false)),
        new("keyword-search", "Rank exact terms with BM25 and inspect their contribution to retrieval.", "Harbor storage degrees",
            new(RagSearchMode.Keyword, Rerank: false)),
        new("hybrid-search", "Fuse the keyword and vector rankings with reciprocal rank fusion.", "Harbor dispatch shipping", new()),
        new("document-chunking", "Pack complete Markdown lines into bounded, citable chunks.", HarborStock, new(),
            ChunkCharacters: SmallChunkCharacters),
        new("embedding-generation", "Inspect the deterministic query and selected chunk vectors.", "Harbor storage", new(RagSearchMode.Vector)),
        new("metadata-filtering", "Restrict the authorized index to equipment before scoring.", HarborStock, new(Topic: RagTopic.Equipment)),
        new("query-rewriting", "Rewrite catalog abbreviations before an exact-term search.", "wkshp hrs",
            new(RagSearchMode.Keyword, Rewrite: true)),
        new("query-expansion", "Retain the original query terms and search with documented alternatives.", "Ridge shipping",
            new(RagSearchMode.Keyword, Expand: true)),
        new("reranking", "Promote chunks that contain the requested typed fact after lexical scoring.",
            "Harbor kit stock units stock count availability", new(RagSearchMode.Keyword)),
        new("context-assembly", "Build bounded model input from authorized facts and omit overflow.", HarborStock,
            new(Topic: RagTopic.Equipment), ContextBytes: SmallContextBytes),
        new("citation-grounding", "Accept only an exact fact and citation from the submitted model context.", "Trail warranty months", new()),
        new("retrieval-evaluation", "Compare retrieval modes against independent document and citation labels.", HarborStock, new(),
            Evaluate: true),
        new("contextual-retrieval", "Compare body-only retrieval with document and section context added to each chunk.",
            "Trail dispatch", new(RagSearchMode.Keyword, Rerank: false, Contextual: true))
    ];

    internal static IReadOnlyList<PatternScenario> Scenarios { get; } = Array.AsReadOnly(Lessons.Select(lesson =>
        new PatternScenario(lesson.Id, lesson.Goal, ChatOperation.Completion, RagGrounding.AdmissionPrompt.Messages,
            Revision: RagGrounding.PromptRevision, Stage: RagGrounding.AdmissionPrompt.Stage,
            OutputFormat: RagGrounding.AdmissionPrompt.OutputFormat,
            PrepareInput: (configuration, token) => Prepare(lesson, configuration, token), OfflineOnly: true)).ToArray());

    private static PreparedPattern Prepare(Lesson lesson, RunConfiguration configuration, CancellationToken cancellationToken)
    {
        var ingestStarted = Stopwatch.GetTimestamp();
        var corpus = DocumentIngestion.Ingest(RagFixture.Sources, RagFixture.Visitor, lesson.ChunkCharacters, cancellationToken);
        var ingestTime = Stopwatch.GetElapsedTime(ingestStarted).TotalMilliseconds;
        var embeddings = new DeterministicEmbeddingProvider();
        var pipeline = new RagPipeline(embeddings);
        var question = configuration.Question?.Trim() ?? lesson.Question;
        var search = pipeline.Search(corpus, question, lesson.Profile, cancellationToken);
        var bodyOnly = lesson.Profile.Contextual
            ? pipeline.Search(corpus, question, lesson.Profile with { Contextual = false }, cancellationToken) : null;
        var contextStarted = Stopwatch.GetTimestamp();
        var context = RagGrounding.Assemble(corpus, search, lesson.ContextBytes, configuration, cancellationToken);
        var contextTime = Stopwatch.GetElapsedTime(contextStarted).TotalMilliseconds;
        var evaluation = lesson.Evaluate ? RagEvaluation.Evaluate(corpus, pipeline, configuration, cancellationToken) : null;
        var evidence = new RagEvidence(corpus.Fingerprint, DocumentIngestion.Revision, embeddings.Revision, InMemoryVectorStore.Revision,
            RagPipeline.Revision, corpus.ChunkCharacters, search.Query,
            corpus.Documents.Where(document => search.IndexedDocuments.Contains(document.Id, StringComparer.Ordinal))
                .Select(document => new RagDocumentView(document.Id, document.Title, document.Topic, document.Subject, document.Markdown.Length,
                    configuration.ShowSources ? document.Markdown : null)).ToArray(),
            corpus.Chunks.Where(chunk => search.IndexedDocuments.Contains(chunk.DocumentId, StringComparer.Ordinal))
                .Select(chunk => new RagChunkView(chunk.Id, chunk.DocumentId, chunk.Heading, chunk.StartLine, chunk.EndLine, chunk.Text.Length,
                    configuration.ShowSources ? chunk.Text : null)).ToArray(),
            corpus.Issues, ingestTime, search.QueryEmbedding, search.ExampleEmbedding,
            new RagRetrievalEvidence(search.Options, search.IndexedDocuments, Matches(search.BeforeRerank), Matches(search.Ranked),
                Matches(search.TopHits), bodyOnly is null ? null : Matches(bodyOnly.Ranked), search.Metrics),
            new RagContextEvidence(context.Status, context.EligibleFacts, context.ContextUtf8Bytes, context.EstimatedInputTokens,
                context.Input, contextTime), Evaluation: evaluation);
        var initial = JsonSerializer.SerializeToElement(evidence, RagGrounding.JsonOptions);
        if (context is not { Prompt: { } prompt, Input: { } input })
        {
            return new PreparedPattern(null, initial, RagGrounding.Abstention);
        }

        return new PreparedPattern(prompt, initial, Evaluate: (reply, token) =>
        {
            token.ThrowIfCancellationRequested();
            var answer = RagGrounding.Validate(reply, context);
            var evaluated = JsonSerializer.SerializeToElement(evidence with { Answer = answer }, RagGrounding.JsonOptions);
            if (answer is { Status: CitationStatus.Accepted, Citation: { } citation, Value: { } value })
            {
                var text = RagGrounding.Answer(input, citation, value);
                return new PatternDecision("The cited value matched an authorized source in the assembled context.",
                    Value: evaluated, DisplayText: text);
            }

            return new PatternDecision("The citation gate rejected the model output.",
                new RunProblem(RunProblemCode.CitationValidationFailed, "The model did not return a supported citation and value."), Value: evaluated);
        });
    }

    private static IReadOnlyList<RagMatch> Matches(IEnumerable<RagHit> hits) => hits.Select(hit =>
        new RagMatch(hit.Chunk.Id, hit.Chunk.DocumentId, hit.Chunk.Topic, hit.KeywordScore, hit.Similarity, hit.FusionScore, hit.RerankScore)).ToArray();

    private sealed record Lesson(string Id, string Goal, string Question, RagSearchOptions Profile,
        int ChunkCharacters = DocumentIngestion.DefaultChunkCharacters, int ContextBytes = RagGrounding.DefaultContextBytes,
        bool Evaluate = false);
}
