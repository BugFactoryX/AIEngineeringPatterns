namespace AIEngineeringPatterns.Core.Runtime;

public enum MessageRole
{
    System,
    User,
    Assistant,
    Tool
}

public enum ChatOperation
{
    Completion,
    Streaming,
    ToolCalling,
    LocalMcp
}

public enum ChatStopReason
{
    Completed,
    Truncated,
    Refused,
    ToolCalls
}

public enum UsageSource
{
    Unknown,
    Reported,
    Simulated
}

public sealed record ChatMessage(MessageRole Role, string Text,
    IReadOnlyList<ToolCall>? ToolCalls = null, string? ToolCallId = null, string? ToolName = null)
{
    internal bool IsValid => Role switch
    {
        MessageRole.Tool => ToolCalls is null && (ToolCallId is null || ToolCall.IsIdentifier(ToolCallId, 128)) &&
            ToolCall.IsIdentifier(ToolName, 64) &&
            !string.IsNullOrWhiteSpace(Text),
        MessageRole.Assistant when ToolCalls is { Count: > 0 } => Text is not null && ToolCallId is null && ToolName is null &&
            ToolCalls.All(call => call is not null && call.HasValidIdentity() && call.Arguments is not null),
        MessageRole.System or MessageRole.User or MessageRole.Assistant => ToolCalls is null && ToolCallId is null && ToolName is null &&
            !string.IsNullOrWhiteSpace(Text),
        _ => false
    };
}

public abstract record ChatOutputFormat
{
    private ChatOutputFormat()
    {
    }

    public sealed record JsonObject : ChatOutputFormat;

    public sealed record JsonSchema : ChatOutputFormat
    {
        public JsonSchema(string name, JsonElement schema)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            if (name.Length > 64 || name.Any(character => !char.IsAsciiLetterOrDigit(character) && character is not ('_' or '-')) ||
                schema.ValueKind != JsonValueKind.Object)
            {
                throw new ArgumentException("A response schema requires a valid name and a JSON object.");
            }

            Name = name;
            Schema = schema.Clone();
        }

        public string Name { get; }

        public JsonElement Schema { get; }
    }
}

public sealed record ChatRequest(IReadOnlyList<ChatMessage> Messages, int MaxOutputTokens, ChatOutputFormat? OutputFormat = null,
    ToolOffer? Tools = null);

public sealed record TokenUsage(int? InputTokens, int? OutputTokens, UsageSource Source)
{
    public static TokenUsage Unknown { get; } = new(null, null, UsageSource.Unknown);

    public long? TotalTokens => (long?)InputTokens + OutputTokens;
}

public sealed record ChatTermination(ChatStopReason Reason, TokenUsage Usage, string? ReportedModel = null);

public sealed record ChatResponse(string Text, ChatTermination Termination, IReadOnlyList<ToolCall>? ToolCalls = null);

public abstract record ChatUpdate
{
    private ChatUpdate()
    {
    }

    public sealed record Text(string Value) : ChatUpdate;

    public sealed record Completed(ChatTermination Termination) : ChatUpdate;
}

public interface IChatProvider
{
    Task<ChatResponse> CompleteAsync(ChatRequest request, CancellationToken cancellationToken);

    IAsyncEnumerable<ChatUpdate> StreamAsync(ChatRequest request, CancellationToken cancellationToken);
}
