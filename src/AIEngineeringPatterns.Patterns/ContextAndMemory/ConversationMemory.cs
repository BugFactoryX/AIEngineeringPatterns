namespace AIEngineeringPatterns.Patterns.ContextAndMemory;

internal enum FixtureOwner { Avery = 1, Blake }

internal sealed record SessionScope(FixtureOwner Owner, string SessionId)
{
    internal bool IsValid => Enum.IsDefined(Owner) && MemorySelection.IsValidSessionId(SessionId);
}

internal sealed record MemoryQuestion(RagSubject Subject, RagField Field)
{
    internal bool IsValid => Enum.IsDefined(Subject) && Enum.IsDefined(Field);
}

internal sealed record MemoryFact(MemoryQuestion Key, int Value)
{
    internal bool IsValid => Key is { IsValid: true } && RagFieldDefinition.All.Any(definition =>
        definition.Field == Key.Field && Value >= definition.Minimum && Value <= definition.Maximum);
}

internal sealed record TurnInput(string Id, string Utterance, MemoryQuestion Question, MemoryFact? Observation = null, bool Retain = false)
{
    internal bool IsValid => MemorySelection.IsValidSessionId(Id) && MemoryPolicy.IsValidText(Utterance) &&
        Question is { IsValid: true } && (Observation is null ? !Retain : Observation.IsValid && Observation.Key == Question);
}

internal sealed record ConversationTurn(int Order, Guid Reservation, TurnInput Input, MemoryModelAnswer? Outcome = null)
{
    internal string? Answer => Outcome is { } response ? MemoryChat.Render(Input.Question, response) : null;
}

internal sealed record SessionSnapshot(SessionScope Scope, Guid Revision, long ExpiresAt, IReadOnlyList<ConversationTurn> Turns)
{
    internal static SessionSnapshot Empty(SessionScope scope) => new(scope, Guid.Empty, 0, []);
}

internal sealed class ConversationMemory(IMemoryStore store, SessionScope scope, TimeProvider time)
{
    internal SessionSnapshot Read(CancellationToken cancellationToken) => store.Read(scope, time.GetUtcNow(), cancellationToken);

    internal ConversationTurn? Replay(SessionSnapshot history, TurnInput input)
    {
        RequireScope(history);
        var existing = history.Turns.FirstOrDefault(turn => turn.Input.Id == input.Id);
        if (existing is null)
        {
            return null;
        }

        if (existing.Input != input)
        {
            throw MemoryPolicy.Conflict();
        }

        return existing.Outcome is not null ? existing : throw MemoryPolicy.Uncertain();
    }

    internal SessionSnapshot Reserve(SessionSnapshot history, TurnInput input, CancellationToken cancellationToken)
    {
        RequireScope(history);
        if (history.Turns.Any(turn => turn.Outcome is null))
        {
            throw MemoryPolicy.Uncertain();
        }

        if (history.Turns.Any(turn => turn.Input.Id == input.Id))
        {
            throw MemoryPolicy.Conflict();
        }

        var turn = new ConversationTurn(history.Turns.Count + 1, Guid.NewGuid(), input);
        return store.Replace(history, [.. history.Turns, turn], time.GetUtcNow(), cancellationToken);
    }

    internal SessionSnapshot Complete(SessionSnapshot reservation, MemoryModelAnswer answer, CancellationToken cancellationToken)
    {
        RequireScope(reservation);
        if (reservation.Turns.LastOrDefault() is not { Outcome: null } pending)
        {
            throw MemoryPolicy.Conflict();
        }

        var turns = reservation.Turns.ToArray();
        turns[^1] = pending with { Outcome = answer };
        return store.Replace(reservation, turns, time.GetUtcNow(), cancellationToken);
    }

    internal bool Delete(CancellationToken cancellationToken) => store.Delete(scope, time.GetUtcNow(), cancellationToken);

    private void RequireScope(SessionSnapshot snapshot)
    {
        if (snapshot.Scope != scope)
        {
            throw MemoryPolicy.Conflict();
        }
    }
}
