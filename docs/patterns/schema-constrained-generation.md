# Schema-Constrained Generation

**Available** · `schema-constrained-generation`

## Problem Statement

An unconstrained response can waste requests on invalid object shapes.

## Technical Background

A model profile can declare provider support for a JSON Schema response format.

## Pattern Overview

The ticket route lesson sends the model a bounded request, then applies the selected local output checks and exposes the outcome.

## Architecture Diagram

```mermaid
flowchart LR
    A["StructuredDemos"] --> B["IChatProvider response"] --> C["TicketOutput"]
```

## Implementation Walkthrough

Send the packaged schema through the provider's declared structured-output capability. Apply the local validators to the response before using it.

## Relevant Source Files

- [StructuredDemos.cs](../../src/AIEngineeringPatterns.Patterns/StructuredOutput/StructuredDemos.cs)
- [TicketOutput.cs](../../src/AIEngineeringPatterns.Patterns/StructuredOutput/TicketOutput.cs)
- [ticket-route.json](../../src/AIEngineeringPatterns.Patterns/StructuredOutput/Schemas/ticket-route.json)
- [PatternWorkflow.cs](../../src/AIEngineeringPatterns.Core/Runtime/PatternWorkflow.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Schema-Constrained Generation** under **Structured Output** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run schema-constrained-generation --json
```

Use `docs schema-constrained-generation` in the same CLI to read the packaged guide.

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "{\"category\":\"delivery\",\"priority\":\"standard\",\"reference\":\"ORD-1042\"}",
  "value": {
    "category": "delivery",
    "priority": "standard",
    "reference": "ORD-1042"
  }
}
```

## Testing

The structured-output tests exercise accepted values, rejected stages and bounded repair. Provider tests cover declared format support and wire mapping.

```sh
dotnet test AIEngineeringPatterns.slnx -c Release --no-build --filter "FullyQualifiedName~StructuredPatternTests|FullyQualifiedName~ProviderContractTests"
```

[StructuredPatternTests.cs](../../tests/AIEngineeringPatterns.Tests/StructuredOutput/StructuredPatternTests.cs) · [ProviderContractTests.cs](../../tests/AIEngineeringPatterns.Tests/Providers/ProviderContractTests.cs)

## Advantages and Disadvantages

Provider-side constraints can reduce malformed results. Endpoint compatibility and local validation still matter.

## Security Considerations

Keep the versioned schema application-owned and enforce capability admission before dispatch.

## Performance Considerations

One schema-aware request and a local check are sufficient for the fixture. The wire schema adds input overhead.

## Common Mistakes

Skipping local checks because the provider accepted a schema overstates the assurance offered by it.

## When to Use

An admitted provider supports the schema shape your workflow needs.

## When Not to Use

The capability is absent or the required rule depends on domain state.
