namespace AIEngineeringPatterns.Patterns.ToolCalling;

public static class SyntheticInventory
{
    internal const string Lookup = "lookup_product";
    internal const string Reserve = "simulate_reservation";
    internal const string Starter = "KIT-1042";
    internal const string Companion = "KIT-2084";
    private static readonly JsonSerializerOptions DisplayJson = new(JsonSerializerDefaults.Web);
    private static readonly JsonElement RequestSchema = LoadSchema("product-request");
    private static readonly ToolDefinition LookupDefinition = new(Lookup, "Read sellable stock and related SKU from the synthetic catalog.",
        RequestSchema, LoadSchema("product-summary"), ToolPermission.CatalogRead, ToolEffect.ReadOnly);
    private static readonly ToolDefinition ReserveDefinition = new(Reserve, "Record a local demonstration reservation for a SKU.",
        RequestSchema, LoadSchema("reservation-result"), ToolPermission.ReservationSimulation, ToolEffect.SimulatedWrite);
    private static readonly IReadOnlyDictionary<string, Product> Products = new Dictionary<string, Product>(StringComparer.Ordinal)
    {
        [Starter] = new("Starter kit", 14, 2, Companion),
        [Companion] = new("Accessory kit", 9, 2, null)
    };

    public static ITool CreateLookup() => CreateLookup(failFirstRead: false);

    internal static ToolRegistry Create(bool failFirstRead = false)
    {
        var reservations = new HashSet<string>(StringComparer.Ordinal);
        return new ToolRegistry(
        [
            CreateLookup(failFirstRead),
            new CatalogTool<ReservationResult>(ReserveDefinition, (request, invocation, cancellationToken) =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!Products.ContainsKey(request.Sku) || !reservations.Add(invocation.OperationId))
                {
                    return ValueTask.FromResult(new Result<ReservationResult>(ToolOutcome.Failed));
                }

                var reservation = new ReservationResult(request.Sku, "SIM-" + request.Sku, "simulated");
                return ValueTask.FromResult(new Result<ReservationResult>(ToolOutcome.Succeeded, reservation));
            })
        ]);
    }

    private static ITool CreateLookup(bool failFirstRead) =>
        new CatalogTool<ProductSummary>(LookupDefinition, async (request, invocation, cancellationToken) =>
        {
            await Task.Yield();
            cancellationToken.ThrowIfCancellationRequested();
            if (failFirstRead && invocation.Attempt == 1)
            {
                return new Result<ProductSummary>(ToolOutcome.TransientFailure);
            }

            if (!Products.TryGetValue(request.Sku, out var product))
            {
                return new Result<ProductSummary>(ToolOutcome.Failed);
            }

            var summary = new ProductSummary(request.Sku, product.Name, product.Units - product.Held, product.RelatedSku);
            return new Result<ProductSummary>(ToolOutcome.Succeeded, summary, summary.RelatedSku);
        });

    private static JsonElement LoadSchema(string name)
    {
        using var document = JsonDocument.Parse(PatternAssets.Read($"ToolCalling.Schemas.{name}.json"));
        return document.RootElement.Clone();
    }

    private sealed record Product(string Name, int Units, int Held, string? RelatedSku);

    private sealed record ProductRequest(string Sku);

    private sealed record ProductSummary(string Sku, string Name, int Sellable, string? RelatedSku);

    private sealed record ReservationResult(string Sku, string Reference, string Status);

    private sealed record Result<T>(ToolOutcome Outcome, T? Value = null, string? RelatedTarget = null) where T : class;

    private sealed class CatalogTool<T>(ToolDefinition definition,
        Func<ProductRequest, ToolInvocation, CancellationToken, ValueTask<Result<T>>> execute) : ITool where T : class
    {
        private readonly JsonSchema _input = JsonSchema.FromText(definition.Signature.InputSchema.GetRawText());
        private readonly JsonSchema _output = JsonSchema.FromText(definition.OutputSchema.GetRawText());

        public ToolDefinition Definition => definition;

        public bool ValidateOutput(JsonElement output) => MatchesSchema(output, _output);

        public ToolBinding? Bind(JsonElement arguments)
        {
            if (!MatchesSchema(arguments, _input) || !arguments.TryGetProperty("sku", out var skuValue) ||
                skuValue.ValueKind != JsonValueKind.String || skuValue.GetString() is not { } sku)
            {
                return null;
            }

            var typed = new ProductRequest(sku);
            return new ToolBinding(typed.Sku, JsonSerializer.SerializeToElement(typed, DisplayJson), async (invocation, token) =>
            {
                var response = await execute(typed, invocation, token);
                if (response.Outcome != ToolOutcome.Succeeded)
                {
                    return new ToolResponse(response.Outcome);
                }

                var data = JsonSerializer.SerializeToElement(response.Value, DisplayJson);
                return new ToolResponse(ToolOutcome.Succeeded, new ToolOutput(data, response.RelatedTarget));
            });
        }

        private static bool MatchesSchema(JsonElement value, JsonSchema schema)
        {
            try
            {
                if (value.ValueKind != JsonValueKind.Object)
                {
                    return false;
                }

                // The registered inventory schemas contain scalar properties. Check decoded names and strings before evaluating them.
                var names = new HashSet<string>(StringComparer.Ordinal);
                return value.EnumerateObject().All(property => names.Add(property.Name) &&
                    (property.Value.ValueKind != JsonValueKind.String || property.Value.GetString() is not null)) && schema.Evaluate(value).IsValid;
            }
            catch (Exception error) when (error is JsonException or InvalidOperationException or ArgumentException)
            {
                return false;
            }
        }
    }
}
