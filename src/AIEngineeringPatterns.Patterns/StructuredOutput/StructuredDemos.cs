namespace AIEngineeringPatterns.Patterns.StructuredOutput;

internal static class StructuredDemos
{
    private static readonly SupportTicket Ticket = new("Track order ORD-1042. Its tracking page has not updated. This is a standard request.",
        TicketCategory.Delivery, "ORD-1042");
    private const string RouteShape = "Use keys category, priority, and reference. Category is delivery, billing, or technical. " +
        "Priority is standard or urgent. Reference is the order ID or null.";
    private const string ValidReply = """{"category":"delivery","priority":"standard","reference":"ORD-1042"}""";
    private const string InvalidReply = """{"category":"delivery","priority":1,"reference":"ORD-1042"}""";
    private const string FencedReply = "```json\n" + ValidReply + "\n```";

    internal static IReadOnlyList<TeachingDemo> Lessons { get; } =
    [
        Demo("json-output", "Request a JSON object through the model's declared JSON output mode.",
            Prompt("json-object", "Return only a JSON object. " + RouteShape, new ChatOutputFormat.JsonObject()), OutputTarget.Object),
        Demo("json-schema-validation", "Check the response keys, enumerations, and value types against the packaged JSON Schema.",
            Prompt("schema-validation", "Write the ticket route as one JSON object. " + RouteShape), OutputTarget.Schema),
        Demo("typed-structured-output", "Deserialize a schema-valid JSON object into a typed ticket route.",
            Prompt("typed-output", "Produce the JSON object for a typed TicketRoute. " + RouteShape), OutputTarget.Typed),
        Demo("output-parsing", "Extract JSON from exactly one fenced Markdown block before interpreting the object.",
            Prompt("parse-envelope", "Place the JSON inside exactly one Markdown json code fence. " + RouteShape), OutputTarget.Object,
            FencedReply, fenced: true),
        Demo("output-validation", "Apply structural validation and then enforce the ticket routing rules.",
            Prompt("validate-output", "Return one JSON route for validation. " + RouteShape), OutputTarget.Business),
        RecoveryDemo(),
        Demo("schema-constrained-generation", "Send the packaged schema to the provider and validate the returned JSON locally.",
            Prompt("strict-schema", "Return the ticket route as JSON using the supplied schema.", TicketOutput.Constraint), OutputTarget.Schema),
        Demo("extract-validate-transform", "Extract a route, validate it, and produce a typed dispatch record with a review deadline.",
            Prompt("extract-route", "Extract the ticket route as one JSON object for dispatch. " + RouteShape), OutputTarget.Dispatch),
        Demo("deterministic-business-validation", "Check the order reference and urgency against synthetic operational records.",
            Prompt("business-rules", "Return a JSON object with the reported route and priority for the order. " + RouteShape), OutputTarget.Business)
    ];

    private static TeachingDemo RecoveryDemo()
    {
        var first = Prompt("initial-output", "Return a ticket route as raw JSON for a downstream parser. " + RouteShape);
        var workflow = new PatternWorkflow(2, responses =>
        {
            var result = TicketOutput.Evaluate(responses[^1], OutputTarget.Business, Ticket);
            if (responses.Count == 1 && result.Problem is { } problem)
            {
                return result with { Observation = "Initial output rejected. One repair request is available.", Next = Repair(problem.Code) };
            }

            return responses.Count == 2 && result.Problem is null
                ? result with { Observation = "Repaired output passed schema and business checks." }
                : result;
        });

        return new TeachingDemo(Scenario("invalid-output-recovery", "Validate an invalid result, then allow one repair within the same request budget.",
            first, workflow),
            new FixtureExchange(first, InvalidReply),
            new FixtureExchange(Repair(RunProblemCode.OutputSchemaFailed), ValidReply));
    }

    private static PatternPrompt Prompt(string stage, string instruction, ChatOutputFormat? format = null) =>
        new(stage, "v1", [new ChatMessage(MessageRole.System, instruction), new ChatMessage(MessageRole.User, Ticket.Text)], format);

    private static PatternPrompt Repair(RunProblemCode problem) => Prompt("repair-output",
        $"Regenerate the route from the original ticket. The previous answer failed with {problem}. Return only raw JSON. {RouteShape}");

    private static TeachingDemo Demo(string id, string goal, PatternPrompt first, OutputTarget target, string reply = ValidReply, bool fenced = false)
    {
        var workflow = new PatternWorkflow(1, responses => TicketOutput.Evaluate(responses[0], target, Ticket, fenced));
        return new TeachingDemo(Scenario(id, goal, first, workflow), new FixtureExchange(first, reply));
    }

    private static PatternScenario Scenario(string id, string goal, PatternPrompt first, PatternWorkflow workflow) =>
        new(id, goal, ChatOperation.Completion, first.Messages, first.Revision, first.Stage, first.OutputFormat, workflow);
}
