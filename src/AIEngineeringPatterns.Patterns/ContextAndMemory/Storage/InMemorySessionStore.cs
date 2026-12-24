namespace AIEngineeringPatterns.Patterns.ContextAndMemory.Storage;

internal sealed class InMemorySessionStore : IMemoryStore
{
    private readonly Dictionary<SessionScope, SessionSnapshot> _sessions = [];

    public SessionSnapshot Read(SessionScope scope, DateTimeOffset now, CancellationToken cancellationToken)
    {
        MemoryPolicy.RequireScope(scope);
        lock (_sessions)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Expire(now);
            return _sessions.GetValueOrDefault(scope) ?? SessionSnapshot.Empty(scope);
        }
    }

    public SessionSnapshot Replace(SessionSnapshot expected, IReadOnlyList<ConversationTurn> turns, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var scope = expected.Scope;
        MemoryPolicy.RequireScope(scope);
        lock (_sessions)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Expire(now);
            var current = _sessions.GetValueOrDefault(scope);
            if (current is null && _sessions.Count >= MemoryPolicy.MaximumSessions)
            {
                throw MemoryPolicy.CapacityExceeded();
            }

            var replacement = MemoryPolicy.Replacement(current ?? SessionSnapshot.Empty(scope), expected, turns, now);
            cancellationToken.ThrowIfCancellationRequested();
            _sessions[scope] = replacement;
            return replacement;
        }
    }

    public bool Delete(SessionScope scope, DateTimeOffset now, CancellationToken cancellationToken)
    {
        MemoryPolicy.RequireScope(scope);
        lock (_sessions)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Expire(now);
            return _sessions.Remove(scope);
        }
    }

    private void Expire(DateTimeOffset now)
    {
        var cutoff = now.ToUnixTimeSeconds();
        var expired = _sessions.Values.Where(snapshot => snapshot.ExpiresAt <= cutoff).Select(snapshot => snapshot.Scope).ToArray();
        foreach (var scope in expired)
        {
            _sessions.Remove(scope);
        }
    }
}
