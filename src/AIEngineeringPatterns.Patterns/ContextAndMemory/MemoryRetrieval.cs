namespace AIEngineeringPatterns.Patterns.ContextAndMemory;

internal enum MemorySearch { None, Keyword, Semantic }

internal sealed record MemoryEntry(int Turn, MemoryFact Fact);

internal sealed record MemoryMatch(MemoryEntry Entry, double Score);

internal static class MemoryRetrieval
{
    private const int TopCount = 3;
    internal static IEmbeddingProvider Embeddings { get; } = new DeterministicEmbeddingProvider();

    internal static IReadOnlyList<MemoryMatch> Find(SessionSnapshot session, string query, MemorySearch search, CancellationToken cancellationToken)
    {
        if (search == MemorySearch.None)
        {
            return [];
        }

        var index = new Dictionary<string, IndexedTurn>(StringComparer.Ordinal);
        foreach (var turn in session.Turns)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (turn is { Outcome: not null, Input.Observation: { } fact })
            {
                var name = RagVocabulary.SubjectName(fact.Key.Subject);
                var field = RagFieldDefinition.All.Single(item => item.Field == fact.Key.Field).Label;
                var text = $"{name} {field} {turn.Input.Utterance}";
                index.Add(turn.Order.ToString("D2", CultureInfo.InvariantCulture), new IndexedTurn(new MemoryEntry(turn.Order, fact), text));
            }
        }

        // The index is built from the current authorized snapshot and lives for this lookup only.
        if (search == MemorySearch.Semantic)
        {
            IVectorStore store = new InMemoryVectorStore(index.Select(item =>
                new VectorEntry(item.Key, Embeddings.Embed(item.Value.Text, cancellationToken))));
            return store.Search(Embeddings.Embed(query, cancellationToken), cancellationToken).Take(TopCount)
                .Select(match => new MemoryMatch(index[match.ChunkId].Entry, match.Similarity)).ToArray();
        }

        var entries = index.Select(item => new KeywordEntry(item.Key, RagVocabulary.Terms(item.Value.Text))).ToArray();
        return KeywordSearch.Rank(entries, RagVocabulary.Terms(query), cancellationToken).Take(TopCount)
            .Select(match => new MemoryMatch(index[match.ChunkId].Entry, match.Score)).ToArray();
    }

    private sealed record IndexedTurn(MemoryEntry Entry, string Text);
}
