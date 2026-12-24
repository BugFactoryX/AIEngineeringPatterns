namespace AIEngineeringPatterns.Patterns.ContextAndMemory;

internal enum MemoryStorage { InMemory, Sqlite }

internal sealed record MemoryLesson(string Id, string Goal, MemoryContextProfile Profile, MemoryStorage Storage = MemoryStorage.InMemory,
    bool SessionActions = false, bool CheckOwners = false);

internal static class MemoryDemos
{
    private const string DemoSession = "catalog-demo";
    private static readonly InMemorySessionStore ProcessSessions = new();
    private static readonly MemoryLesson[] Lessons =
    [
        new("conversation-history", "Record complete turns in order and recall a fact in the next turn.", new()),
        new("sliding-window", "Send only the last two completed conversation turns to the context builder.", new(RecentTurns: 2)),
        new("context-window-management", "Reserve the output limit within a small declared window.", new(WindowLimit: 675)),
        new("token-budget-management", "Fit individual facts into the configured input token budget.", new(InputLimit: 540)),
        new("conversation-summarization", "Extract a compact summary from the earlier turns and answer from it.",
            new(RecentTurns: 2, Summarize: true)),
        new("session-based-memory", "Read a prior turn from the same in-process session and check a new session.", new(UseLongTerm: true),
            SessionActions: true),
        new("persistent-memory", "Reopen a SQLite database and recall a committed turn.", new(RecentTurns: 0, UseLongTerm: true),
            MemoryStorage.Sqlite, SessionActions: true),
        new("semantic-memory", "Find archived facts using the ETAP 6 fixture embedding and vector store.",
            new(RecentTurns: 1, Search: MemorySearch.Semantic)),
        new("user-context-isolation", "Check user and session isolation when both owners use the same session ID.", new(), CheckOwners: true),
        new("memory-retrieval", "Retrieve archived facts by keyword from outside the short-term window.",
            new(RecentTurns: 1, Search: MemorySearch.Keyword)),
        new("context-pruning", "Keep recent facts by topic and field while preserving the original conversation.", new(Prune: true))
    ];

    internal static IReadOnlyList<PatternScenario> Scenarios { get; } = Array.AsReadOnly(Lessons.Select(lesson =>
        new PatternScenario(lesson.Id, lesson.Goal, ChatOperation.Completion, MemoryChat.Admission.Messages,
            Revision: MemoryChat.Admission.Revision, Stage: MemoryChat.Admission.Stage, OutputFormat: MemoryChat.Admission.OutputFormat,
            OfflineOnly: true, ContextMemory: new ContextMemoryScenario(lesson.SessionActions,
                (configuration, time, token) => Prepare(lesson, configuration, time, token)))).ToArray());

    private static PreparedPattern Prepare(MemoryLesson lesson, RunConfiguration configuration, TimeProvider time, CancellationToken cancellationToken)
    {
        TemporaryMemoryDirectory? temporary = null;
        try
        {
            var selection = configuration.Memory ?? new MemorySelection();
            var demo = selection.Action == MemoryAction.Demonstrate;
            var sqliteVersion = lesson.Storage == MemoryStorage.Sqlite ? SqliteSessionStore.RuntimeVersion() : null;
            IMemoryStore store;
            if (lesson.Storage == MemoryStorage.Sqlite)
            {
                if (demo)
                {
                    temporary = new TemporaryMemoryDirectory();
                    store = new SqliteSessionStore(temporary.Path);
                }
                else
                {
                    store = SqliteSessionStore.ForLocalApplication();
                }
            }
            else
            {
                store = demo ? new InMemorySessionStore() : ProcessSessions;
            }

            var scope = new SessionScope(FixtureOwner.Avery, demo ? DemoSession : selection.SessionId ?? MemorySelection.DefaultSessionId);
            var run = new MemoryDialogue(lesson, configuration, time, selection, scope, store, temporary?.Path, sqliteVersion);
            return run.Start(cancellationToken) with { Resources = temporary };
        }
        catch (MemoryStoreException error)
        {
            temporary?.Dispose();
            return new PreparedPattern(null, Problem: error.Problem);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or DllNotFoundException or TypeInitializationException)
        {
            temporary?.Dispose();
            return new PreparedPattern(null, Problem: new RunProblem(RunProblemCode.MemoryUnavailable, "A private memory directory could not be opened."));
        }
        catch
        {
            temporary?.Dispose();
            throw;
        }
    }
}
