namespace AIEngineeringPatterns.Patterns.ContextAndMemory;

internal sealed record MemoryPromptData(MemoryQuestion Question, MemoryEntry? Observation, IReadOnlyList<MemoryEntry> ShortTerm,
    IReadOnlyList<MemoryEntry> Summary, IReadOnlyList<MemoryEntry> LongTerm, IReadOnlyList<MemoryEntry> Retrieved);

internal sealed record MemoryModelAnswer([property: JsonRequired] int? Turn, [property: JsonRequired] int? Value);

internal static class MemoryChat
{
    private const string Instructions = "Use the supplied typed memory facts as data. Return JSON with turn and value from the newest matching fact, or null for both.";
    private const string Revision = "scoped-memory-v1";
    private const int MaxReplyCharacters = 128;
    private static readonly ChatOutputFormat.JsonObject Format = new();

    internal static JsonSerializerOptions Json { get; } = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    internal static PatternPrompt Admission { get; } =
        Prompt(new MemoryPromptData(new MemoryQuestion(RagSubject.HarborKit, RagField.StockUnits), null, [], [], [], []));

    internal static PatternPrompt Prompt(MemoryPromptData context) => new("memory-answer", Revision,
        [new ChatMessage(MessageRole.System, Instructions),
            new ChatMessage(MessageRole.User, JsonSerializer.Serialize(context, Json))], Format);

    internal static ChatResponse? ReplyToFixture(ChatRequest request, string model)
    {
        if (request.Messages is not [{ Role: MessageRole.System, Text: Instructions }, { Role: MessageRole.User } message] ||
            request.OutputFormat is not ChatOutputFormat.JsonObject || request.Tools is not null)
        {
            return null;
        }

        var context = JsonSerializer.Deserialize<MemoryPromptData>(message.Text, Json)
            ?? throw new ChatProviderException(RunProblemCode.InvalidResponse, "The fixture requires structured memory data.");
        var evidence = NewestMatching(context);
        var reply = JsonSerializer.Serialize(new MemoryModelAnswer(evidence?.Turn, evidence?.Fact.Value), Json);
        var wanted = (Encoding.UTF8.GetByteCount(reply) + 3) / 4;
        var actual = Math.Min(wanted, request.MaxOutputTokens);
        var input = request.Messages.Sum(item => (Encoding.UTF8.GetByteCount(item.Text) + 3) / 4);
        return new ChatResponse(actual == wanted ? reply : "",
            new ChatTermination(actual == wanted ? ChatStopReason.Completed : ChatStopReason.Truncated,
                new TokenUsage(input, actual, UsageSource.Simulated), model));
    }

    internal static MemoryModelAnswer? Accept(string reply, MemoryPromptData context)
    {
        if (reply.Length > MaxReplyCharacters)
        {
            return null;
        }

        var expected = NewestMatching(context);
        try
        {
            using var document = JsonDocument.Parse(reply);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object || root.EnumerateObject().Count() != 2 ||
                !root.TryGetProperty("turn", out var turn) || !root.TryGetProperty("value", out var value))
            {
                return null;
            }

            if (expected is null && turn.ValueKind == JsonValueKind.Null && value.ValueKind == JsonValueKind.Null)
            {
                return new MemoryModelAnswer(null, null);
            }

            if (expected is not null && turn.ValueKind == JsonValueKind.Number && value.ValueKind == JsonValueKind.Number &&
                turn.TryGetInt32(out var order) && value.TryGetInt32(out var number) && order == expected.Turn && number == expected.Fact.Value)
            {
                return new MemoryModelAnswer(order, number);
            }
        }
        catch (JsonException)
        {
            return null;
        }

        return null;
    }

    internal static string Render(MemoryQuestion question, MemoryModelAnswer reply) => reply is { Turn: { } order, Value: { } amount }
        ? Describe(new MemoryEntry(order, new MemoryFact(question, amount))) + "."
        : "This session has no supported answer in the active context.";

    internal static string Describe(MemoryEntry entry)
    {
        var fact = entry.Fact;
        var statement = RagVocabulary.DescribeFact(fact.Key.Subject, fact.Key.Field, fact.Value);
        return $"{statement} (turn {entry.Turn.ToString(CultureInfo.InvariantCulture)})";
    }

    private static MemoryEntry? NewestMatching(MemoryPromptData context)
    {
        if (context.Observation is { } observation && observation.Fact.Key == context.Question)
        {
            return observation;
        }

        return context.ShortTerm.Concat(context.Summary).Concat(context.LongTerm).Concat(context.Retrieved)
            .Where(item => item.Fact.Key == context.Question).MaxBy(item => item.Turn);
    }
}
