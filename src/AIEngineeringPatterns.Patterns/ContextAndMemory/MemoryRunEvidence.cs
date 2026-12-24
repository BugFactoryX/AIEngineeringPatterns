namespace AIEngineeringPatterns.Patterns.ContextAndMemory;

internal sealed record ConversationTurnView(int Order, string TurnId, bool Completed,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? User,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Assistant);

internal sealed record MemoryTurnEvidence(string TurnId, MemoryPromptData ActiveContext, MemoryContextBudget Budget,
    IReadOnlyList<int> WindowCandidateTurns, IReadOnlyList<string> Summary, MemorySearch Retrieval, IReadOnlyList<MemoryMatch> Matches,
    double BuildMilliseconds);

internal sealed record MemoryIsolationEvidence(bool NewSessionEmpty, bool? OtherOwnerStartedEmpty, bool? OwnHistorySurvivedOtherOwnerWrite);

internal sealed record MemoryRunEvidence(string SessionId, MemoryAction Action, MemoryStorage Storage, string? SqliteVersion,
    int RetentionDays, int CompletedTurns, int RestoredCompletedTurns, bool Replayed, bool Deleted, MemoryIsolationEvidence? Isolation,
    IReadOnlyList<ConversationTurnView> ConversationHistory, IReadOnlyList<MemoryEntry> LongTermMemory, IReadOnlyList<MemoryTurnEvidence> ModelTurns);
