namespace AIEngineeringPatterns.Patterns.Retrieval;

internal sealed record KeywordEntry(string ChunkId, IReadOnlyList<string> Terms);

internal sealed record KeywordMatch(string ChunkId, double Score);

internal static class KeywordSearch
{
    private const double Saturation = 1.2;
    private const double LengthWeight = 0.75;

    internal static IReadOnlyList<KeywordMatch> Rank(IReadOnlyList<KeywordEntry> entries, IReadOnlyList<string> query,
        CancellationToken cancellationToken)
    {
        if (entries.Count == 0 || query.Count == 0)
        {
            return [];
        }

        var averageLength = Math.Max(1, entries.Average(entry => entry.Terms.Count));
        var weightedTerms = new List<QueryTerm>(query.Count);
        foreach (var term in query.Distinct(StringComparer.Ordinal))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var documentFrequency = entries.Count(entry => entry.Terms.Contains(term, StringComparer.Ordinal));
            var idf = Math.Log(1 + ((entries.Count - documentFrequency + 0.5) / (documentFrequency + 0.5)));
            weightedTerms.Add(new QueryTerm(term, idf));
        }

        var hits = new List<KeywordMatch>();
        foreach (var entry in entries)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var lengthAdjustment = Saturation * ((1 - LengthWeight) + LengthWeight * entry.Terms.Count / averageLength);
            var score = 0d;
            foreach (var term in weightedTerms)
            {
                var frequency = entry.Terms.Count(candidate => string.Equals(candidate, term.Text, StringComparison.Ordinal));
                score += term.Weight * frequency * (Saturation + 1) / (frequency + lengthAdjustment);
            }

            if (score > 0)
            {
                hits.Add(new KeywordMatch(entry.ChunkId, score));
            }
        }

        return hits.OrderByDescending(hit => hit.Score).ThenBy(hit => hit.ChunkId, StringComparer.Ordinal).ToArray();
    }

    private sealed record QueryTerm(string Text, double Weight);
}
