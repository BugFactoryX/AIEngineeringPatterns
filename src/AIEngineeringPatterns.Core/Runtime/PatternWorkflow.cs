namespace AIEngineeringPatterns.Core.Runtime;

public sealed record PatternPrompt(
    string Stage, string Revision, IReadOnlyList<ChatMessage> Messages, ChatOutputFormat? OutputFormat = null, ToolOffer? Tools = null)
{
    private const int MessageTokenAllowance = 16;
    private const int RequestTokenAllowance = 32;

    public long EstimateInputTokens()
    {
        // The UTF-8 byte count and protocol overhead bound input conservatively for these lessons.
        var schemaBytes = OutputFormat is ChatOutputFormat.JsonSchema schema
            ? Encoding.UTF8.GetByteCount(schema.Schema.GetRawText()) + schema.Name.Length
            : 0;
        var toolBytes = Tools is null ? 0 : JsonSerializer.SerializeToUtf8Bytes(Tools).Length;
        return (long)RequestTokenAllowance + schemaBytes + toolBytes + Messages.Sum(message =>
            (long)Encoding.UTF8.GetByteCount(message.Text) + MessageTokenAllowance +
            (message.ToolCalls is null ? 0 : JsonSerializer.SerializeToUtf8Bytes(message.ToolCalls).Length) +
            (message.ToolCallId?.Length ?? 0) + (message.ToolName?.Length ?? 0));
    }

    public string Fingerprint()
    {
        // Preserve the message representation for the existing text and structured output workflows.
        byte[] bytes;
        if (Tools is not null || Messages.Any(message => message.Role == MessageRole.Tool || message.ToolCalls is not null))
        {
            // Existing tool-only prompts retain their fingerprints. A combined prompt must identify its output format as well.
            bytes = OutputFormat is null
                ? JsonSerializer.SerializeToUtf8Bytes(new { Revision, Messages, Tools })
                : JsonSerializer.SerializeToUtf8Bytes(new
                {
                    Revision,
                    Messages,
                    Tools,
                    Format = OutputFormat.GetType().Name,
                    Schema = OutputFormat as ChatOutputFormat.JsonSchema
                });
        }
        else
        {
            bytes = JsonSerializer.SerializeToUtf8Bytes(new
            {
                Revision,
                Messages = Messages.Select(message => new { message.Role, message.Text }),
                Format = OutputFormat?.GetType().Name,
                Schema = OutputFormat as ChatOutputFormat.JsonSchema
            });
        }

        return Convert.ToHexStringLower(SHA256.HashData(bytes));
    }

    internal bool IsValid => !string.IsNullOrWhiteSpace(Stage) && !string.IsNullOrWhiteSpace(Revision) &&
        Messages is { Count: > 0 } && Messages.All(message => message is { IsValid: true });
}

public sealed record PatternWorkflow(int MaxRequests, Func<IReadOnlyList<string>, PatternDecision> Evaluate);

public sealed record PatternDecision(
    string Observation, RunProblem? Problem = null, PatternPrompt? Next = null, JsonElement? Value = null, string? DisplayText = null);

public sealed record PreparedPattern(
    PatternPrompt? Prompt, JsonElement? Evidence = null, string? Text = null,
    Func<string, CancellationToken, PatternDecision>? Evaluate = null, RunProblem? Problem = null,
    IDisposable? Resources = null);

public sealed record RunStep(
    string Stage, string PromptRevision, string PromptFingerprint, TokenUsage Usage,
    string? Observation = null, RunProblemCode? ProblemCode = null);
