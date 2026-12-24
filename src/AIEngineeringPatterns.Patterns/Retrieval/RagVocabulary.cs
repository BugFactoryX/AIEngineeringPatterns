namespace AIEngineeringPatterns.Patterns.Retrieval;

internal enum RagConcept { Harbor, Trail, Repairs, Stock, Dispatch, Storage, Warranty, Hours }

internal static class RagVocabulary
{
    private static readonly Regex TokenPattern = new("[a-z0-9]+", RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
    private static readonly HashSet<string> StopWords = new(StringComparer.Ordinal)
    {
        "a", "an", "and", "are", "at", "can", "does", "for", "how", "in", "is", "it", "kit", "many", "of", "on", "the", "what", "when", "where"
    };

    private static readonly Dictionary<string, RagConcept> Concepts = new(StringComparer.Ordinal)
    {
        ["harbor"] = RagConcept.Harbor,
        ["dock"] = RagConcept.Harbor,
        ["quay"] = RagConcept.Harbor,
        ["trail"] = RagConcept.Trail,
        ["ridge"] = RagConcept.Trail,
        ["trek"] = RagConcept.Trail,
        ["repair"] = RagConcept.Repairs,
        ["workshop"] = RagConcept.Repairs,
        ["maintenance"] = RagConcept.Repairs,
        ["stock"] = RagConcept.Stock,
        ["inventory"] = RagConcept.Stock,
        ["availability"] = RagConcept.Stock,
        ["available"] = RagConcept.Stock,
        ["supply"] = RagConcept.Stock,
        ["count"] = RagConcept.Stock,
        ["dispatch"] = RagConcept.Dispatch,
        ["shipping"] = RagConcept.Dispatch,
        ["delivery"] = RagConcept.Dispatch,
        ["send"] = RagConcept.Dispatch,
        ["sends"] = RagConcept.Dispatch,
        ["transit"] = RagConcept.Dispatch,
        ["storage"] = RagConcept.Storage,
        ["temperature"] = RagConcept.Storage,
        ["degrees"] = RagConcept.Storage,
        ["warranty"] = RagConcept.Warranty,
        ["guarantee"] = RagConcept.Warranty,
        ["coverage"] = RagConcept.Warranty,
        ["opening"] = RagConcept.Hours,
        ["hour"] = RagConcept.Hours,
        ["hours"] = RagConcept.Hours
    };

    internal static string[] Terms(string text) => TokenPattern.Matches(text.ToLowerInvariant())
        .Select(match => match.Value).Where(term => !StopWords.Contains(term)).ToArray();

    internal static RagConcept? Concept(string term) => Concepts.TryGetValue(term, out var concept) ? concept : null;

    internal static string SubjectName(RagSubject subject) => subject switch
    {
        RagSubject.HarborKit => "Harbor kit",
        RagSubject.TrailKit => "Trail kit",
        RagSubject.RepairDesk => "Repair desk",
        _ => throw new ArgumentOutOfRangeException(nameof(subject))
    };

    internal static string DescribeFact(RagSubject subject, RagField field, int value)
    {
        var name = SubjectName(subject);
        var definition = RagFieldDefinition.All.Single(item => item.Field == field);
        var quantity = $"{value.ToString(CultureInfo.InvariantCulture)} {definition.Unit}";
        return field switch
        {
            RagField.StockUnits => $"{name} stock is {quantity}",
            RagField.DispatchDays => $"{name} dispatch takes {quantity}",
            RagField.StorageCelsius => $"{name} storage is {quantity}",
            RagField.WarrantyMonths => $"{name} warranty lasts {quantity}",
            RagField.OpeningHour => $"{name} opens at {value.ToString("00", CultureInfo.InvariantCulture)}:00",
            _ => throw new ArgumentOutOfRangeException(nameof(field))
        };
    }
}
