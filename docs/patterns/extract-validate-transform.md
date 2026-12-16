# Extract-Validate-Transform

**Available** · `extract-validate-transform`

## Problem Statement

A support ticket route is useful to other systems only after it becomes a valid dispatch decision.

## Technical Background

Stages extract a candidate, validate it, and project it into a separate dispatch representation.

## Pattern Overview

The ticket route lesson sends the model a bounded request, then applies the selected local output checks and exposes the outcome.

## Architecture Diagram

```mermaid
flowchart LR
    A["StructuredDemos"] --> B["IChatProvider response"] --> C["TicketOutput"] --> D["TicketDispatch"]
```

## Implementation Walkthrough

Validate the route and resolve its queue and review deadline. The returned data shows a projected dispatch without external writes.

## Relevant Source Files

- [StructuredDemos.cs](../../src/AIEngineeringPatterns.Patterns/StructuredOutput/StructuredDemos.cs)
- [TicketOutput.cs](../../src/AIEngineeringPatterns.Patterns/StructuredOutput/TicketOutput.cs)
- [ticket-route.json](../../src/AIEngineeringPatterns.Patterns/StructuredOutput/Schemas/ticket-route.json)
- [PatternWorkflow.cs](../../src/AIEngineeringPatterns.Core/Runtime/PatternWorkflow.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Extract-Validate-Transform** under **Structured Output** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run extract-validate-transform --json
```

Use `docs extract-validate-transform` in the same CLI to read the packaged guide.

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "{\"category\":\"delivery\",\"priority\":\"standard\",\"reference\":\"ORD-1042\"}",
  "value": {
    "queue": "delivery-review",
    "reference": "ORD-1042",
    "reviewWithinMinutes": 240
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

A separate mapping keeps model output out of destination-specific types. The business mapping needs versioned tests.

## Security Considerations

Resolve queues from application policy. Treat model fields as proposed labels and references.

## Performance Considerations

One model extraction dominates local validation and transformation work.

## Common Mistakes

Accepting a model-generated queue name as a trusted dispatcher target bypasses the policy map.

## When to Use

A model extracts data that has one deterministic downstream mapping.

## When Not to Use

A consumer needs the original fields only or an actual side effect still needs approval.
