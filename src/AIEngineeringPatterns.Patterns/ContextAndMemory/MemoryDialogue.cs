namespace AIEngineeringPatterns.Patterns.ContextAndMemory;

internal sealed class MemoryDialogue(MemoryLesson lesson, RunConfiguration configuration, TimeProvider time, MemorySelection selection,
    SessionScope scope, IMemoryStore store, string? temporaryDirectory, string? sqliteVersion)
{
    private static readonly MemoryQuestion HarborStock = new(RagSubject.HarborKit, RagField.StockUnits);
    private static readonly MemoryQuestion RepairHours = new(RagSubject.RepairDesk, RagField.OpeningHour);
    private static readonly TurnInput SaveHarbor = new("remember-harbor", "I counted 12 sellable Harbor kits.", HarborStock,
        new MemoryFact(HarborStock, 12), Retain: true);
    private static readonly TurnInput RecallHarbor = new("recall-harbor", "How many Harbor kits are in stock?", HarborStock);
    private static readonly TurnInput[] Transcript =
    [
        Observed("trail-stock", "The trail shelf holds five kits.", RagSubject.TrailKit, RagField.StockUnits, 5),
        Observed("harbor-temperature", "The dry shelf stays at 18 degrees.", RagSubject.HarborKit, RagField.StorageCelsius, 18),
        Observed("harbor-count", "The Harbor stock ledger recorded 12 units.", RagSubject.HarborKit, RagField.StockUnits, 12),
        Observed("trail-warranty", "Trail kit warranty covers 18 months.", RagSubject.TrailKit, RagField.WarrantyMonths, 18),
        Observed("trail-dispatch", "Trail dispatch takes four days.", RagSubject.TrailKit, RagField.DispatchDays, 4)
    ];

    private readonly List<MemoryTurnEvidence> _steps = [];
    private ConversationMemory _memory = new(store, scope, time);
    private ActiveTurn? _active;
    private MemoryIsolationEvidence? _isolation;
    private int _restored;

    internal PreparedPattern Start(CancellationToken cancellationToken)
    {
        switch (selection.Action)
        {
            case MemoryAction.Delete:
                var removed = _memory.Delete(cancellationToken);
                return new PreparedPattern(null, Evidence(SessionSnapshot.Empty(scope), deleted: removed),
                    removed ? "The selected session was deleted." : "The selected session is empty.");
            case MemoryAction.Resume:
                var recovered = _memory.Read(cancellationToken);
                if (_memory.Replay(recovered, SaveHarbor) is null)
                {
                    return new PreparedPattern(null, Evidence(recovered),
                        Problem: new RunProblem(RunProblemCode.MemoryNotFound, "Save a turn in this session before resuming."));
                }

                _restored = recovered.Turns.Count(turn => turn.Outcome is not null);
                return Stage(RecallHarbor, recovered, cancellationToken);
            case MemoryAction.Save:
                return Stage(SaveHarbor, _memory.Read(cancellationToken), cancellationToken);
            default:
                var history = _memory.Read(cancellationToken);
                foreach (var turn in Transcript)
                {
                    history = RecordFixture(_memory, history, turn, cancellationToken);
                }

                if (lesson.SessionActions || lesson.CheckOwners)
                {
                    _isolation = CheckIsolation(cancellationToken);
                }

                var first = lesson.Profile.Search != MemorySearch.None || lesson.Profile.Summarize
                    ? Observed("remember-repair", "I checked that the repair desk opens at 9.", RepairHours.Subject, RepairHours.Field, 9)
                    : SaveHarbor;
                return Stage(first, history, cancellationToken);
        }
    }

    private PreparedPattern Stage(TurnInput input, SessionSnapshot history, CancellationToken cancellationToken)
    {
        if (_memory.Replay(history, input) is { Answer: { } answer })
        {
            return new PreparedPattern(null, Evidence(history, replayed: true), answer);
        }

        var context = MemoryContextBuilder.Build(history, input, lesson.Profile, configuration, cancellationToken);
        _steps.Add(new MemoryTurnEvidence(input.Id, context.Data, context.Budget, context.RecentTurnOrders, context.Summary,
            lesson.Profile.Search, context.Retrieved, context.ElapsedMilliseconds));
        if (!context.Fits)
        {
            return new PreparedPattern(null, Evidence(history), Problem: new RunProblem(RunProblemCode.BudgetExceeded,
                "The mandatory memory prompt does not fit the input budget."));
        }

        var reserved = _memory.Reserve(history, input, cancellationToken);
        _active = new ActiveTurn(reserved, context);
        return new PreparedPattern(MemoryChat.Prompt(context.Data), Evidence(reserved), Evaluate: Advance);
    }

    private PatternDecision Advance(string reply, CancellationToken cancellationToken)
    {
        var turn = _active ?? throw new InvalidOperationException("A memory response requires a reserved turn.");
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            var accepted = MemoryChat.Accept(reply, turn.Context.Data);
            if (accepted is null)
            {
                return new PatternDecision("The response did not match the authorized memory context.",
                    new RunProblem(RunProblemCode.InvalidResponse, "The fixture returned a fact outside the active context."),
                    Value: Evidence(turn.Reservation));
            }

            var completed = _memory.Complete(turn.Reservation, accepted, cancellationToken);
            if (selection.Action != MemoryAction.Demonstrate || _steps.Count == 2)
            {
                var answer = MemoryChat.Render(turn.Context.Data.Question, accepted);
                return new PatternDecision("The validated response was committed as a complete turn.", Value: Evidence(completed), DisplayText: answer);
            }

            if (lesson.SessionActions)
            {
                var reopened = temporaryDirectory is null ? store : new SqliteSessionStore(temporaryDirectory);
                _memory = new ConversationMemory(reopened, scope, time);
                completed = _memory.Read(cancellationToken);
                _restored = completed.Turns.Count(item => item.Outcome is not null);
            }

            var question = lesson.Profile.Search == MemorySearch.Semantic
                ? RecallHarbor with { Utterance = "Quay supply" } : RecallHarbor;
            var next = Stage(question, completed, cancellationToken);
            return new PatternDecision("Committed the prior turn and built the next context.", next.Problem, next.Prompt, next.Evidence);
        }
        catch (MemoryStoreException error)
        {
            return new PatternDecision("The memory operation stopped.", error.Problem);
        }
    }

    private MemoryIsolationEvidence CheckIsolation(CancellationToken cancellationToken)
    {
        var newSession = new ConversationMemory(store, scope with { SessionId = "second-bench" }, time);
        var empty = newSession.Read(cancellationToken).Turns.Count == 0;
        if (!lesson.CheckOwners)
        {
            return new MemoryIsolationEvidence(empty, null, null);
        }

        var other = new ConversationMemory(store, scope with { Owner = FixtureOwner.Blake }, time);
        var otherHistory = other.Read(cancellationToken);
        var otherEmpty = otherHistory.Turns.Count == 0;
        var own = _memory.Read(cancellationToken);
        var otherUpdated = RecordFixture(other, otherHistory,
            Observed("other-stock", "The other fixture catalog holds 97 kits.", HarborStock.Subject, HarborStock.Field, 97),
            cancellationToken);
        var unchanged = otherUpdated.Turns.Count == otherHistory.Turns.Count + 1 &&
            _memory.Read(cancellationToken).Turns.SequenceEqual(own.Turns);
        return new MemoryIsolationEvidence(empty, otherEmpty, unchanged);
    }

    private JsonElement Evidence(SessionSnapshot snapshot, bool replayed = false, bool deleted = false)
    {
        var history = snapshot.Turns.Select(turn => new ConversationTurnView(turn.Order, turn.Input.Id, turn.Outcome is not null,
            selection.ShowHistory ? turn.Input.Utterance : null, selection.ShowHistory ? turn.Answer : null)).ToArray();
        var retained = snapshot.Turns.Where(turn => turn.Outcome is not null && turn.Input.Retain && turn.Input.Observation is not null)
            .Select(turn => new MemoryEntry(turn.Order, turn.Input.Observation!)).ToArray();
        return JsonSerializer.SerializeToElement(new MemoryRunEvidence(scope.SessionId, selection.Action, lesson.Storage, sqliteVersion,
            MemoryPolicy.RetentionDays, history.Count(turn => turn.Completed), _restored, replayed, deleted, _isolation, history, retained, _steps),
            MemoryChat.Json);
    }

    private static TurnInput Observed(string id, string utterance, RagSubject subject, RagField field, int value)
    {
        var question = new MemoryQuestion(subject, field);
        return new TurnInput(id, utterance, question, new MemoryFact(question, value));
    }

    private static SessionSnapshot RecordFixture(ConversationMemory memory, SessionSnapshot history, TurnInput input, CancellationToken cancellationToken)
    {
        var fact = input.Observation ?? throw new InvalidOperationException("The transcript fixture requires an observation.");
        var reserved = memory.Reserve(history, input, cancellationToken);
        return memory.Complete(reserved, new MemoryModelAnswer(reserved.Turns.Count, fact.Value), cancellationToken);
    }

    private sealed record ActiveTurn(SessionSnapshot Reservation, MemoryContext Context);
}
