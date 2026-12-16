namespace AIEngineeringPatterns.Patterns.ContextAndMemory;

internal sealed record MemoryContextProfile(int RecentTurns = MemoryPolicy.MaximumTurns, int? WindowLimit = null, int? InputLimit = null,
    bool Summarize = false, bool Prune = false, bool UseLongTerm = false, MemorySearch Search = MemorySearch.None);

internal sealed record MemoryContextBudget(int Window, int InputLimit, int ReservedOutput, int EffectiveInput,
    long BeforeOptimization, long AfterOptimization, int OmittedForBudget);

internal sealed record MemoryContext(MemoryPromptData Data, MemoryContextBudget Budget, IReadOnlyList<MemoryMatch> Retrieved,
    IReadOnlyList<int> RecentTurnOrders, IReadOnlyList<string> Summary, double ElapsedMilliseconds, bool Fits);

internal static class MemoryContextBuilder
{
    private const int SummaryFacts = 3;

    internal static MemoryContext Build(SessionSnapshot history, TurnInput input, MemoryContextProfile profile, RunConfiguration configuration,
        CancellationToken cancellationToken)
    {
        var started = Stopwatch.GetTimestamp();
        cancellationToken.ThrowIfCancellationRequested();
        var limits = configuration.Limits;
        var window = Math.Min(configuration.Profile.ContextWindowTokens ?? int.MaxValue, profile.WindowLimit ?? int.MaxValue);
        var maxInput = Math.Min(limits.MaxInputTokens, profile.InputLimit ?? int.MaxValue);
        var allowed = Math.Max(0, Math.Min(maxInput, window - limits.MaxOutputTokens));

        var completed = history.Turns.Where(turn => turn.Outcome is not null).ToArray();
        var observations = completed.Where(turn => turn.Input.Observation is not null)
            .Select(turn => new MemoryEntry(turn.Order, turn.Input.Observation!)).ToArray();
        var observation = input.Observation is { } current ? new MemoryEntry(history.Turns.Count + 1, current) : null;
        var recentTurns = completed.TakeLast(profile.RecentTurns).ToArray();
        var firstRecentOrder = recentTurns.FirstOrDefault()?.Order ?? int.MaxValue;
        var recentCandidates = observations.Where(item => item.Turn >= firstRecentOrder).Reverse();
        if (profile.Prune)
        {
            recentCandidates = recentCandidates.DistinctBy(item => item.Fact.Key);
        }

        var matches = MemoryRetrieval.Find(history, input.Utterance, profile.Search, cancellationToken);
        var retainedCandidates = profile.UseLongTerm
            ? completed.Where(turn => turn.Input.Retain && turn.Input.Observation is not null)
                .Select(turn => new MemoryEntry(turn.Order, turn.Input.Observation!)).Reverse() : [];
        var summaryCandidates = profile.Summarize
            ? observations.Where(item => item.Turn < firstRecentOrder).Reverse().DistinctBy(item => item.Fact.Key).Take(SummaryFacts)
            : [];
        var baseline = MemoryChat.Prompt(new MemoryPromptData(input.Question, observation, observations, [], [], [])).EstimateInputTokens();
        var recent = new List<MemoryEntry>();
        var summary = new List<MemoryEntry>();
        var retained = new List<MemoryEntry>();
        var retrieved = new List<MemoryEntry>();
        var data = new MemoryPromptData(input.Question, observation, recent, summary, retained, retrieved);
        var used = new HashSet<int>();
        var skipped = new HashSet<int>();
        var minimum = MemoryChat.Prompt(data).EstimateInputTokens();
        if (minimum <= allowed)
        {
            AddWithinBudget(matches.Select(item => item.Entry), retrieved);
            AddWithinBudget(retainedCandidates, retained);
            AddWithinBudget(recentCandidates, recent);
            AddWithinBudget(summaryCandidates, summary);
        }

        var active = data with
        {
            ShortTerm = recent.OrderBy(item => item.Turn).ToArray(),
            Summary = summary.OrderBy(item => item.Turn).ToArray(),
            LongTerm = retained.OrderBy(item => item.Turn).ToArray(),
            Retrieved = retrieved.ToArray()
        };
        var after = MemoryChat.Prompt(active).EstimateInputTokens();
        return new MemoryContext(active,
            new MemoryContextBudget(window, maxInput, limits.MaxOutputTokens, allowed, baseline, after, skipped.Count),
            matches, recentTurns.Select(item => item.Order).ToArray(), active.Summary.Select(MemoryChat.Describe).ToArray(),
            Stopwatch.GetElapsedTime(started).TotalMilliseconds, after <= allowed);

        void AddWithinBudget(IEnumerable<MemoryEntry> candidates, List<MemoryEntry> destination)
        {
            foreach (var entry in candidates)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!used.Add(entry.Turn))
                {
                    continue;
                }

                destination.Add(entry);
                if (MemoryChat.Prompt(data).EstimateInputTokens() > allowed)
                {
                    destination.RemoveAt(destination.Count - 1);
                    used.Remove(entry.Turn);
                    skipped.Add(entry.Turn);
                }
                else
                {
                    skipped.Remove(entry.Turn);
                }
            }
        }
    }
}
