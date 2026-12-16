namespace AIEngineeringPatterns.Patterns.Retrieval;

public interface IEmbeddingProvider
{
    string Revision { get; }

    IReadOnlyList<double> Embed(string text, CancellationToken cancellationToken);
}

public sealed class DeterministicEmbeddingProvider : IEmbeddingProvider
{
    public string Revision => "synthetic-concepts-v1";

    public IReadOnlyList<double> Embed(string text, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var values = new double[Enum.GetValues<RagConcept>().Length];
        foreach (var term in RagVocabulary.Terms(text))
        {
            if (RagVocabulary.Concept(term) is { } concept)
            {
                values[(int)concept] = 1;
            }
        }

        return Array.AsReadOnly(values);
    }
}

public sealed record VectorEntry(string ChunkId, IReadOnlyList<double> Embedding);

public sealed record VectorMatch(string ChunkId, double Similarity);

public interface IVectorStore
{
    IReadOnlyList<VectorMatch> Search(IReadOnlyList<double> embedding, CancellationToken cancellationToken);
}

public sealed class InMemoryVectorStore : IVectorStore
{
    internal const string Revision = "memory-cosine-v1";
    private readonly IReadOnlyList<VectorEntry> _entries;

    public InMemoryVectorStore(IEnumerable<VectorEntry> entries)
    {
        var normalized = new List<VectorEntry>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        int? dimensions = null;
        foreach (var entry in entries)
        {
            if (string.IsNullOrWhiteSpace(entry.ChunkId) || !seen.Add(entry.ChunkId) ||
                (dimensions is { } existing && entry.Embedding.Count != existing))
            {
                throw new ArgumentException("Vector entries require unique IDs and one shared dimension.", nameof(entries));
            }

            dimensions = entry.Embedding.Count;
            normalized.Add(new VectorEntry(entry.ChunkId, Normalize(entry.Embedding)));
        }

        _entries = normalized.AsReadOnly();
    }

    public IReadOnlyList<VectorMatch> Search(IReadOnlyList<double> embedding, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_entries.Count > 0 && embedding.Count != _entries[0].Embedding.Count)
        {
            throw new ArgumentException("The query and index vector dimensions differ.", nameof(embedding));
        }

        var query = Normalize(embedding);
        var matches = new List<VectorMatch>();
        foreach (var entry in _entries)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var dot = 0d;
            for (var index = 0; index < query.Length; index++)
            {
                dot += query[index] * entry.Embedding[index];
            }

            if (dot > 0)
            {
                matches.Add(new VectorMatch(entry.ChunkId, Math.Min(dot, 1)));
            }
        }

        return matches.OrderByDescending(match => match.Similarity)
            .ThenBy(match => match.ChunkId, StringComparer.Ordinal).ToArray();
    }

    private static double[] Normalize(IReadOnlyList<double> vector)
    {
        if (vector.Count == 0 || vector.Any(value => !double.IsFinite(value)))
        {
            throw new ArgumentException("Embeddings require a nonempty vector of finite values.", nameof(vector));
        }

        // Scaling before taking the norm keeps finite inputs safe from overflow and underflow.
        var scale = vector.Max(value => Math.Abs(value));
        if (scale == 0)
        {
            return new double[vector.Count];
        }

        var values = vector.Select(value => value / scale).ToArray();
        var norm = Math.Sqrt(values.Sum(value => value * value));
        return values.Select(value => value / norm).ToArray();
    }
}
