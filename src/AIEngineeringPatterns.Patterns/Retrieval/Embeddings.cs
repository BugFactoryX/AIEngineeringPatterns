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
