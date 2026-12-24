namespace AIEngineeringPatterns.Patterns.Retrieval;

internal enum RagWorkspace { Catalog = 1, Partner }

internal enum RagReader { Visitor = 1, Curator }

internal enum RagTopic { Equipment = 1, Service, Notices }

internal enum RagSubject { HarborKit = 1, TrailKit, RepairDesk }

internal enum RagField { StockUnits = 1, DispatchDays, StorageCelsius, WarrantyMonths, OpeningHour }

internal enum RagPublication { Evidence = 1, SearchOnly }

internal sealed record RagScope(RagWorkspace Workspace, RagReader Reader)
{
    internal bool Allows(RagSource source) => Enum.IsDefined(Workspace) && Enum.IsDefined(Reader) &&
        Workspace == source.Workspace && (source.Owner is null || source.Owner == Reader);
}

// Scope and publication are registered by the host. Markdown cannot supply this metadata.
internal sealed record RagSource(string Id, RagWorkspace Workspace, RagReader? Owner, RagTopic Topic,
    RagSubject Subject, RagPublication Publication, string Markdown);

internal sealed record RagFact(RagField Field, int Value, int Line);

internal sealed record RagFieldDefinition(RagField Field, string Label, string Unit, int Minimum, int Maximum)
{
    internal static IReadOnlyList<RagFieldDefinition> All { get; } =
    [
        new(RagField.StockUnits, "Stock units", "units", 0, 10_000),
        new(RagField.DispatchDays, "Dispatch days", "days", 0, 60),
        new(RagField.StorageCelsius, "Storage degrees", "°C", -40, 60),
        new(RagField.WarrantyMonths, "Warranty months", "months", 0, 120),
        new(RagField.OpeningHour, "Opening hour", "", 0, 23)
    ];
}

internal sealed record RagDocument(string Id, string Title, RagTopic Topic, RagSubject Subject, string Markdown);

internal sealed record RagChunk(string Id, string DocumentId, string Heading, int StartLine, int EndLine,
    string Text, RagTopic Topic, RagSubject Subject, IReadOnlyList<RagFact> Facts);

internal enum RagDocumentError { InvalidDescriptor, DuplicateDocument, InvalidMarkdown, InvalidFact }

internal sealed record RagDocumentIssue(string DocumentId, RagDocumentError Error);

internal sealed record RagCorpus(string Fingerprint, IReadOnlyList<RagDocument> Documents, IReadOnlyList<RagChunk> Chunks,
    IReadOnlyList<RagDocumentIssue> Issues, int ChunkCharacters, RagScope Scope);
