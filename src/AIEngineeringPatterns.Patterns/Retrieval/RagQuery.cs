namespace AIEngineeringPatterns.Patterns.Retrieval;

internal sealed record RagQuery(string Original, string Normalized, string Rewritten, IReadOnlyList<string> AddedTerms,
    IReadOnlyList<string> SearchTerms, RagSubject? Subject, RagField? Field)
{
    private static readonly Dictionary<string, string> Rewrites = new(StringComparer.Ordinal)
    {
        ["wkshp"] = "repair",
        ["hrs"] = "opening",
        ["inv"] = "stock"
    };

    private static readonly Dictionary<string, string> ExpansionTerms = new(StringComparer.Ordinal)
    {
        ["quay"] = "harbor",
        ["ridge"] = "trail",
        ["shipping"] = "dispatch",
        ["supply"] = "stock",
        ["guarantee"] = "warranty"
    };

    internal static RagQuery Process(string question, bool rewrite, bool expand)
    {
        var terms = RagVocabulary.Terms(question);
        var rewritten = rewrite ? terms.Select(term => Rewrites.GetValueOrDefault(term, term)).ToArray() : terms;
        var added = expand ? rewritten.Where(ExpansionTerms.ContainsKey).Select(term => ExpansionTerms[term])
            .Except(rewritten, StringComparer.Ordinal).ToArray() : [];
        var searchTerms = rewritten.Concat(added).Distinct(StringComparer.Ordinal).ToArray();
        var concepts = rewritten.Select(RagVocabulary.Concept).Distinct().ToArray();
        var subjects = concepts.Select(concept => concept switch
        {
            RagConcept.Harbor => RagSubject.HarborKit,
            RagConcept.Trail => RagSubject.TrailKit,
            RagConcept.Repairs => RagSubject.RepairDesk,
            _ => (RagSubject?)null
        }).OfType<RagSubject>().ToArray();
        var fields = concepts.Select(concept => concept switch
        {
            RagConcept.Stock => RagField.StockUnits,
            RagConcept.Dispatch => RagField.DispatchDays,
            RagConcept.Storage => RagField.StorageCelsius,
            RagConcept.Warranty => RagField.WarrantyMonths,
            RagConcept.Hours => RagField.OpeningHour,
            _ => (RagField?)null
        }).OfType<RagField>().ToArray();
        return new RagQuery(question, string.Join(' ', terms), string.Join(' ', rewritten), added, searchTerms,
            subjects is [var subject] ? subject : null, fields is [var field] ? field : null);
    }
}
