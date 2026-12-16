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

internal interface IMemoryStore
{
    SessionSnapshot Read(SessionScope scope, DateTimeOffset now, CancellationToken cancellationToken);

    SessionSnapshot Replace(SessionSnapshot expected, IReadOnlyList<ConversationTurn> turns, DateTimeOffset now, CancellationToken cancellationToken);

    bool Delete(SessionScope scope, DateTimeOffset now, CancellationToken cancellationToken);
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

internal sealed class MemoryStoreException(RunProblemCode code, string message) : Exception(message)
{
    internal RunProblem Problem { get; } = new(code, message);
}

internal static class MemoryPolicy
{
    internal const int MaximumTurns = 32;
    internal const int MaximumSessions = 64;
    internal const int RetentionDays = 7;
    private const int MaximumMessageCharacters = 240;

    internal static bool IsValidText(string? value) => value is { Length: > 0 and <= MaximumMessageCharacters } &&
        !string.IsNullOrWhiteSpace(value) && !value.Any(char.IsControl);

    internal static void RequireScope(SessionScope scope)
    {
        if (!scope.IsValid)
        {
            throw new MemoryStoreException(RunProblemCode.InvalidConfiguration, "The session scope is invalid.");
        }
    }

    internal static SessionSnapshot Replacement(SessionSnapshot current, SessionSnapshot expected, IReadOnlyList<ConversationTurn> turns, DateTimeOffset now)
    {
        if (current.Revision != expected.Revision || current.Scope != expected.Scope)
        {
            throw Conflict();
        }

        if (turns.Count > MaximumTurns)
        {
            throw CapacityExceeded();
        }

        var result = new SessionSnapshot(current.Scope, Guid.NewGuid(), now.AddDays(RetentionDays).ToUnixTimeSeconds(),
            Array.AsReadOnly(turns.ToArray()));
        return ValidateStored(result, current.Scope, result.ExpiresAt);
    }

    internal static SessionSnapshot ValidateStored(SessionSnapshot? snapshot, SessionScope scope, long expiresAt)
    {
        if (snapshot is null || snapshot.Scope != scope || snapshot.Revision == Guid.Empty || snapshot.ExpiresAt != expiresAt ||
            snapshot.Turns is not { Count: > 0 and <= MaximumTurns })
        {
            throw Corrupted();
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (var index = 0; index < snapshot.Turns.Count; index++)
        {
            var turn = snapshot.Turns[index];
            if (turn is null || turn.Order != index + 1 || turn.Reservation == Guid.Empty || turn.Input is not { IsValid: true } ||
                !seen.Add(turn.Input.Id) || (turn.Outcome is null ? index != snapshot.Turns.Count - 1 : !IsSupportedOutcome(snapshot, turn)))
            {
                throw Corrupted();
            }
        }

        return snapshot;
    }

    internal static MemoryStoreException Conflict() =>
        new(RunProblemCode.MemoryConflict, "The session changed or the turn identity is already in use.");

    internal static MemoryStoreException Uncertain() =>
        new(RunProblemCode.MemoryUncertain, "The previous turn has no committed response. Use a new session or explicitly delete this one.");

    internal static MemoryStoreException Corrupted() =>
        new(RunProblemCode.MemoryCorrupted, "The memory database or stored session has an invalid format.");

    internal static MemoryStoreException CapacityExceeded() =>
        new(RunProblemCode.MemoryCapacityExceeded, "The synthetic memory capacity was reached.");

    private static bool IsSupportedOutcome(SessionSnapshot snapshot, ConversationTurn turn)
    {
        if (turn.Input.Observation is { } observation)
        {
            return turn.Outcome is { Turn: { } order, Value: { } amount } &&
                order == turn.Order && amount == observation.Value;
        }

        return turn.Outcome switch
        {
            { Turn: null, Value: null } => true,
            { Turn: > 0 and var order, Value: { } amount } when order < turn.Order =>
                snapshot.Turns[order - 1] is { Outcome: not null, Input.Observation: { } fact } &&
                    fact.Key == turn.Input.Question && fact.Value == amount,
            _ => false
        };
    }
}
