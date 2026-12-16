namespace AIEngineeringPatterns.Core.Runtime;

public enum MemoryAction
{
    Demonstrate,
    Save,
    Resume,
    Delete
}

public sealed record MemorySelection(MemoryAction Action = MemoryAction.Demonstrate, string? SessionId = null, bool ShowHistory = false)
{
    public const string DefaultSessionId = "workbench";
    public const int MaximumSessionIdLength = 32;

    public static bool IsValidSessionId(string? value) => value is { Length: > 0 and <= MaximumSessionIdLength } &&
        (char.IsAsciiLetterLower(value[0]) || char.IsAsciiDigit(value[0])) &&
        value.All(character => char.IsAsciiLetterLower(character) || char.IsAsciiDigit(character) || character == '-');
}

public sealed record ContextMemoryScenario(bool SupportsSessionActions,
    Func<RunConfiguration, TimeProvider, CancellationToken, PreparedPattern> Prepare)
{
    internal int RequestLimit(MemorySelection? selection) => selection?.Action switch
    {
        MemoryAction.Delete => 0,
        MemoryAction.Save or MemoryAction.Resume => 1,
        _ => 2
    };
}
