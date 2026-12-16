namespace AIEngineeringPatterns.Patterns.Retrieval;

internal static class RagFixture
{
    internal static RagScope Visitor { get; } = new(RagWorkspace.Catalog, RagReader.Visitor);

    internal static IReadOnlyList<RagSource> Sources { get; } = Array.AsReadOnly(new[]
    {
        Source("harbor-stock", RagTopic.Equipment, RagSubject.HarborKit),
        Source("harbor-card", RagTopic.Equipment, RagSubject.HarborKit),
        Source("harbor-dispatch", RagTopic.Equipment, RagSubject.HarborKit),
        Source("trail-stock", RagTopic.Equipment, RagSubject.TrailKit),
        Source("trail-dispatch", RagTopic.Equipment, RagSubject.TrailKit),
        Source("repair-desk", RagTopic.Service, RagSubject.RepairDesk),
        Source("harbor-bulletin", RagTopic.Notices, RagSubject.HarborKit, RagPublication.SearchOnly),
        Source("invalid-sheet", RagTopic.Equipment, RagSubject.HarborKit),
        Source("owner-stock", RagTopic.Equipment, RagSubject.HarborKit, owner: RagReader.Curator),
        Source("partner-stock", RagTopic.Equipment, RagSubject.HarborKit, workspace: RagWorkspace.Partner)
    });

    private static RagSource Source(string id, RagTopic topic, RagSubject subject,
        RagPublication publication = RagPublication.Evidence, RagReader? owner = null, RagWorkspace workspace = RagWorkspace.Catalog) =>
        new(id, workspace, owner, topic, subject, publication, PatternAssets.Read($"Retrieval.Documents.{id}.md"));
}
