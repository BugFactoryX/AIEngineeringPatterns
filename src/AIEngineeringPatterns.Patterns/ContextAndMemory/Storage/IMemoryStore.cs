namespace AIEngineeringPatterns.Patterns.ContextAndMemory.Storage;

internal interface IMemoryStore
{
    SessionSnapshot Read(SessionScope scope, DateTimeOffset now, CancellationToken cancellationToken);

    SessionSnapshot Replace(SessionSnapshot expected, IReadOnlyList<ConversationTurn> turns, DateTimeOffset now, CancellationToken cancellationToken);

    bool Delete(SessionScope scope, DateTimeOffset now, CancellationToken cancellationToken);
}
