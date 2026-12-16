namespace AIEngineeringPatterns.Tests.ContextAndMemory;

public sealed class MemoryStoreTests
{
    private static readonly MemoryQuestion Stock = new(RagSubject.HarborKit, RagField.StockUnits);
    private static readonly SessionScope Primary = new(FixtureOwner.Avery, "main");

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void StoreKeepsOrderedTurnsAndSeparatesBothScopeKeys(bool persistent)
    {
        using var home = persistent ? new TestMemoryHome() : null;
        IMemoryStore store = home?.Open() ?? (IMemoryStore)new InMemorySessionStore();
        var clock = new MemoryClock();
        var own = new ConversationMemory(store, Primary, clock);
        var sameOwner = new ConversationMemory(store, Primary with { SessionId = "other" }, clock);
        var sameSession = new ConversationMemory(store, Primary with { Owner = FixtureOwner.Blake }, clock);

        Save(own, Draft("initial", 12));
        Save(own, Draft("later", 17));
        Save(sameOwner, Draft("initial", 44));
        Save(sameSession, Draft("initial", 97));

        var reopened = new ConversationMemory(home?.Open() ?? store, Primary, clock);
        var history = reopened.Read(CancellationToken.None);
        Assert.Equal([1, 2], history.Turns.Select(turn => turn.Order));
        Assert.Equal(["initial", "later"], history.Turns.Select(turn => turn.Input.Id));
        Assert.Equal([12, 17], history.Turns.Select(turn => turn.Outcome!.Value!.Value));
        Assert.Equal("Harbor kit stock is 12 units (turn 1).", reopened.Replay(history, Draft("initial", 12))!.Answer);
        Assert.Equal(RunProblemCode.MemoryConflict,
            Assert.Throws<MemoryStoreException>(() => reopened.Replay(history, Draft("initial", 999))).Problem.Code);
        Assert.Equal(44, Assert.Single(sameOwner.Read(CancellationToken.None).Turns).Outcome!.Value);
        Assert.Equal(97, Assert.Single(sameSession.Read(CancellationToken.None).Turns).Outcome!.Value);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void InterruptedReservationSurvivesReopeningAndCannotResurrectAfterDeletion(bool persistent)
    {
        using var home = persistent ? new TestMemoryHome() : null;
        IMemoryStore store = home?.Open() ?? (IMemoryStore)new InMemorySessionStore();
        var clock = new MemoryClock();
        var first = new ConversationMemory(store, Primary, clock);
        var second = new ConversationMemory(home?.Open() ?? store, Primary, clock);
        var draft = Draft("reserve", 12);
        var stale = second.Read(CancellationToken.None);
        var pending = first.Reserve(first.Read(CancellationToken.None), draft, CancellationToken.None);

        Assert.Equal(RunProblemCode.MemoryConflict,
            Assert.Throws<MemoryStoreException>(() => second.Reserve(stale, draft, CancellationToken.None)).Problem.Code);
        Assert.Equal(RunProblemCode.MemoryUncertain,
            Assert.Throws<MemoryStoreException>(() => second.Replay(second.Read(CancellationToken.None), draft)).Problem.Code);
        Assert.True(second.Delete(CancellationToken.None));
        Save(second, draft);

        Assert.Equal(RunProblemCode.MemoryConflict, Assert.Throws<MemoryStoreException>(() =>
            first.Complete(pending, new MemoryModelAnswer(1, 12), CancellationToken.None)).Problem.Code);
        Assert.NotEqual(pending.Revision, second.Read(CancellationToken.None).Revision);
        Assert.Single(second.Read(CancellationToken.None).Turns);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RetentionExpiresOneScopeAndExplicitDeletionRemovesItsRetrievalEntries(bool persistent)
    {
        using var home = persistent ? new TestMemoryHome() : null;
        IMemoryStore store = home?.Open() ?? (IMemoryStore)new InMemorySessionStore();
        var clock = new MemoryClock();
        var first = new ConversationMemory(store, Primary, clock);
        var other = new ConversationMemory(store, Primary with { SessionId = "other" }, clock);
        Save(first, Draft("earlier", 12));
        clock.Advance(TimeSpan.FromDays(2));
        Save(other, Draft("later", 44));
        clock.Advance(TimeSpan.FromDays(5));

        Assert.Empty(first.Read(CancellationToken.None).Turns);
        var retained = other.Read(CancellationToken.None);
        Assert.Equal(44, Assert.Single(MemoryRetrieval.Find(retained, "Quay supply", MemorySearch.Semantic, CancellationToken.None)).Entry.Fact.Value);
        Assert.True(other.Delete(CancellationToken.None));
        Assert.Empty(MemoryRetrieval.Find(other.Read(CancellationToken.None), "Quay supply", MemorySearch.Semantic, CancellationToken.None));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ACancelledReservationDoesNotWriteATurn(bool persistent)
    {
        using var home = persistent ? new TestMemoryHome() : null;
        IMemoryStore store = home?.Open() ?? (IMemoryStore)new InMemorySessionStore();
        var memory = new ConversationMemory(store, Primary, new MemoryClock());
        var initial = memory.Read(CancellationToken.None);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.Throws<OperationCanceledException>(() => memory.Reserve(initial, Draft("cancel", 12), cancellation.Token));
        Assert.Empty(memory.Read(CancellationToken.None).Turns);
    }

    [Fact]
    public void ACancelledSqliteCompletionLeavesAnUncertainTurnAfterReopening()
    {
        using var home = new TestMemoryHome();
        var clock = new MemoryClock();
        var first = new ConversationMemory(home.Open(), Primary, clock);
        var input = Draft("cancel", 12);
        var reservation = first.Reserve(first.Read(CancellationToken.None), input, CancellationToken.None);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.Throws<OperationCanceledException>(() => first.Complete(reservation, new MemoryModelAnswer(1, 12), cancellation.Token));

        var reopened = new ConversationMemory(home.Open(), Primary, clock);
        var history = reopened.Read(CancellationToken.None);
        Assert.Null(Assert.Single(history.Turns).Outcome);
        Assert.Equal(RunProblemCode.MemoryUncertain,
            Assert.Throws<MemoryStoreException>(() => reopened.Replay(history, input)).Problem.Code);
    }

    [Fact]
    public void MalformedDatabaseIsReportedAndItsContentsArePreserved()
    {
        using var home = new TestMemoryHome();
        var clock = new MemoryClock();
        var store = home.Open();
        var memory = new ConversationMemory(store, Primary, clock);
        Save(memory, Draft("initial", 12));
        var corrupt = Enumerable.Repeat((byte)0x3F, 128).ToArray();
        File.WriteAllBytes(home.Database, corrupt);

        Assert.Equal(RunProblemCode.MemoryCorrupted,
            Assert.Throws<MemoryStoreException>(() => store.Read(Primary, clock.GetUtcNow(), CancellationToken.None)).Problem.Code);
        Assert.Equal(corrupt, File.ReadAllBytes(home.Database));
    }

    [Fact]
    public void UnrecognizedSchemaPreventsRetentionFromMutatingTheDatabase()
    {
        using var home = new TestMemoryHome();
        var clock = new MemoryClock();
        var memory = new ConversationMemory(home.Open(), Primary, clock);
        Save(memory, Draft("initial", 12));
        using var connection = home.Connect();
        using var command = connection.CreateCommand();
        command.CommandText = "CREATE TABLE unrelated (note TEXT)";
        command.ExecuteNonQuery();
        clock.Advance(TimeSpan.FromDays(MemoryPolicy.RetentionDays + 1));

        Assert.Equal(RunProblemCode.MemoryCorrupted, Assert.Throws<MemoryStoreException>(() => memory.Read(CancellationToken.None)).Problem.Code);
        command.CommandText = "SELECT count(*) FROM sessions";
        Assert.Equal(1L, command.ExecuteScalar());
    }

    [Theory]
    [InlineData("UPDATE sessions SET snapshot = json_set(snapshot, '$.turns[0].answer', 'foreign response')")]
    [InlineData("UPDATE sessions SET snapshot = json_set(snapshot, '$.turns[0].outcome.value', 999)")]
    [InlineData("UPDATE sessions SET snapshot = json_set(snapshot, '$.turns[0].outcome', json('{\"turn\":null,\"value\":null}'))")]
    [InlineData("UPDATE sessions SET snapshot = json_set(snapshot, '$.turns[0].outcome', json('{}'))")]
    [InlineData("UPDATE sessions SET snapshot = json_set(snapshot, '$.scope.owner', 2)")]
    public void KnownScopeRejectsAnInvalidStoredOutcomeOrPayload(string sql)
    {
        using var home = new TestMemoryHome();
        var clock = new MemoryClock();
        var memory = new ConversationMemory(home.Open(), Primary, clock);
        Save(memory, Draft("initial", 12));
        using var connection = home.Connect();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();

        var reopened = new ConversationMemory(home.Open(), Primary, clock);
        Assert.Equal(RunProblemCode.MemoryCorrupted, Assert.Throws<MemoryStoreException>(() => reopened.Read(CancellationToken.None)).Problem.Code);
    }

    [Fact]
    public void AnInvalidStorageAncestorIsReportedAsAnUnavailableStore()
    {
        using var home = new TestMemoryHome();
        var blocked = Path.Combine(home.Path, "unavailable");
        File.WriteAllText(blocked, "a fixture file");
        try
        {
            var store = new SqliteSessionStore(Path.Combine(blocked, SqliteSessionStore.StoreDirectory));
            Assert.Equal(RunProblemCode.MemoryUnavailable, Assert.Throws<MemoryStoreException>(() =>
                store.Delete(Primary, new MemoryClock().GetUtcNow(), CancellationToken.None)).Problem.Code);
        }
        finally
        {
            File.Delete(blocked);
        }
    }

    private static TurnInput Draft(string id, int value) =>
        new(id, $"Synthetic stock observation {value}.", Stock, new MemoryFact(Stock, value), Retain: true);

    private static void Save(ConversationMemory memory, TurnInput draft)
    {
        var reserved = memory.Reserve(memory.Read(CancellationToken.None), draft, CancellationToken.None);
        var value = draft.Observation?.Value ?? throw new InvalidOperationException("The fixture requires an observation.");
        memory.Complete(reserved, new MemoryModelAnswer(reserved.Turns.Count, value), CancellationToken.None);
    }

    private sealed class MemoryClock : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => _now;

        internal void Advance(TimeSpan duration) => _now += duration;
    }
}

internal sealed class TestMemoryHome : IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("aipatterns-test-memory-");

    internal string Path => _directory.FullName;

    internal string Database => System.IO.Path.Combine(StorePath, SqliteSessionStore.DatabaseName);

    private string StorePath => System.IO.Path.Combine(Path, SqliteSessionStore.StoreDirectory);

    internal SqliteSessionStore Open() => new(StorePath);

    internal SqliteConnection Connect()
    {
        var settings = new SqliteConnectionStringBuilder { DataSource = Database, Pooling = false };
        var connection = new SqliteConnection(settings.ToString());
        try
        {
            connection.Open();
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    public void Dispose()
    {
        if (Directory.Exists(StorePath))
        {
            foreach (var suffix in new[] { "", "-journal", "-wal", "-shm" })
            {
                File.Delete(Database + suffix);
            }

            Directory.Delete(StorePath);
        }

        _directory.Delete();
    }
}
