namespace AIEngineeringPatterns.Patterns.StructuredOutput;

internal enum OutputTarget
{
    Object,
    Schema,
    Typed,
    Business,
    Dispatch
}

internal enum TicketCategory
{
    Delivery,
    Billing,
    Technical
}

internal sealed record SupportTicket(string Text, TicketCategory Category, string? Reference);

internal static class TicketOutput
{
    private const string FenceOpen = "```json";
    private const string FenceClose = "```";
    private const int UrgentReviewMinutes = 30;
    private const int StandardReviewMinutes = 240;
    private static readonly string SchemaText = PatternAssets.Read("StructuredOutput.Schemas.ticket-route.json");
    private static readonly JsonSchema Schema = JsonSchema.FromText(SchemaText);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters =
        {
            new JsonStringEnumConverter<TicketCategory>(JsonNamingPolicy.CamelCase, allowIntegerValues: false),
            new JsonStringEnumConverter<Priority>(JsonNamingPolicy.CamelCase, allowIntegerValues: false)
        }
    };
    private static readonly JsonDocumentOptions DocumentOptions = new() { MaxDepth = 16, AllowDuplicateProperties = false };
    private static readonly IReadOnlyDictionary<string, Priority> OpenOrders = new Dictionary<string, Priority>(StringComparer.Ordinal)
    {
        ["ORD-1042"] = Priority.Standard,
        ["ORD-2084"] = Priority.Urgent
    };

    internal static ChatOutputFormat.JsonSchema Constraint { get; } = LoadConstraint();

    internal static PatternDecision Evaluate(string response, OutputTarget target, SupportTicket ticket, bool fenced = false)
    {
        try
        {
            using var document = JsonDocument.Parse(fenced ? Unwrap(response) : response, DocumentOptions);
            var value = document.RootElement;
            if (value.ValueKind != JsonValueKind.Object)
            {
                return Fail(RunProblemCode.OutputParseFailed, "The model output must contain a JSON object.");
            }

            if (!HasReadableStrings(value))
            {
                return Fail(RunProblemCode.OutputParseFailed, "The model output contains invalid JSON text.");
            }

            return target == OutputTarget.Object
                ? new PatternDecision("Parsed one JSON object.", Value: value.Clone())
                : Validate(value, target, ticket);
        }
        catch (Exception error) when (error is JsonException or InvalidOperationException)
        {
            return Fail(RunProblemCode.OutputParseFailed, "The model output is malformed JSON or has an invalid envelope.");
        }
    }

    private static PatternDecision Validate(JsonElement value, OutputTarget target, SupportTicket ticket)
    {
        if (!Schema.Evaluate(value).IsValid)
        {
            return Fail(RunProblemCode.OutputSchemaFailed, "The JSON object does not meet the ticket route schema.");
        }

        if (target == OutputTarget.Schema)
        {
            return new PatternDecision("The object passed local JSON Schema validation.", Value: value.Clone());
        }

        var route = value.Deserialize<TicketRoute>(JsonOptions)
            ?? throw new JsonException("The response did not contain a ticket route.");
        if (target == OutputTarget.Typed)
        {
            return new PatternDecision("The schema-valid object was mapped to a TicketRoute.",
                Value: JsonSerializer.SerializeToElement(route, JsonOptions));
        }

        var associated = route.Category == ticket.Category && string.Equals(route.Reference, ticket.Reference, StringComparison.Ordinal);
        var eligible = route.Category == TicketCategory.Delivery
            ? route.Reference is not null && OpenOrders.TryGetValue(route.Reference, out var allowed) && allowed == route.Priority
            : route.Reference is null && route.Priority == Priority.Standard;
        if (!associated || !eligible)
        {
            return Fail(RunProblemCode.BusinessValidationFailed, "The category, order reference, and priority conflict with the synthetic support records.");
        }

        if (target == OutputTarget.Dispatch)
        {
            var queue = route.Category switch
            {
                TicketCategory.Delivery => "delivery-review",
                TicketCategory.Billing => "billing-review",
                _ => "technical-review"
            };
            var dispatch = new TicketDispatch(queue, route.Reference,
                route.Priority == Priority.Urgent ? UrgentReviewMinutes : StandardReviewMinutes);
            return new PatternDecision("Extracted, validated, and transformed the route into a dispatch record.",
                Value: JsonSerializer.SerializeToElement(dispatch, JsonOptions));
        }

        return new PatternDecision("The route passed schema and deterministic business checks.",
            Value: JsonSerializer.SerializeToElement(route, JsonOptions));
    }

    private static bool HasReadableStrings(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.Object => value.EnumerateObject().All(property => HasReadableStrings(property.Value)),
        JsonValueKind.Array => value.EnumerateArray().All(HasReadableStrings),
        JsonValueKind.String => value.GetString() is not null,
        _ => true
    };

    private static string Unwrap(string response)
    {
        var trimmed = response.Trim().Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        if (!trimmed.StartsWith(FenceOpen + "\n", StringComparison.Ordinal) ||
            !trimmed.EndsWith("\n" + FenceClose, StringComparison.Ordinal) ||
            trimmed.Length <= FenceOpen.Length + FenceClose.Length + 2)
        {
            throw new JsonException("Expected one fenced JSON block.");
        }

        return trimmed[(FenceOpen.Length + 1)..^(FenceClose.Length + 1)];
    }

    private static ChatOutputFormat.JsonSchema LoadConstraint()
    {
        using var document = JsonDocument.Parse(SchemaText);
        return new ChatOutputFormat.JsonSchema("ticket_route", document.RootElement);
    }

    private static PatternDecision Fail(RunProblemCode code, string message) => new(message, new RunProblem(code, message));

    private enum Priority
    {
        Standard,
        Urgent
    }

    private sealed record TicketRoute(TicketCategory Category, Priority Priority, string? Reference);

    private sealed record TicketDispatch(string Queue, string? Reference, int ReviewWithinMinutes);
}
