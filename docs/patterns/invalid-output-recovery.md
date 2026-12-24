# Invalid Output Recovery

**Available** · `invalid-output-recovery`

## Problem Statement

A single fixable defect in model output can block a useful workflow.

## Technical Background

A bounded recovery workflow classifies a repairable failure, asks again and applies the same validators.

## Pattern Overview

The ticket route lesson sends the model a bounded request, then applies the selected local output checks and exposes the outcome.

## Architecture Diagram

```mermaid
flowchart LR
    A["StructuredDemos"] --> B["IChatProvider response"] --> C["TicketOutput"] --> D["PatternWorkflow repair decision"]
```

## Implementation Walkthrough

The initial priority is numeric and fails local schema validation. One fresh request regenerates the JSON from the original ticket.

## Relevant Source Files

- [StructuredDemos.cs](../../src/AIEngineeringPatterns.Patterns/StructuredOutput/StructuredDemos.cs)
- [TicketOutput.cs](../../src/AIEngineeringPatterns.Patterns/StructuredOutput/TicketOutput.cs)
- [ticket-route.json](../../src/AIEngineeringPatterns.Patterns/StructuredOutput/Schemas/ticket-route.json)
- [PatternWorkflow.cs](../../src/AIEngineeringPatterns.Core/Runtime/PatternWorkflow.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Invalid Output Recovery** under **Structured Output** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run invalid-output-recovery --json
```

Use `docs invalid-output-recovery` in the same CLI to read the packaged guide.

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "{\"category\":\"delivery\",\"priority\":\"standard\",\"reference\":\"ORD-1042\"}",
  "steps": [
    {
      "stage": "initial-output",
      "problemCode": "outputSchemaFailed"
    },
    {
      "stage": "repair-output",
      "problemCode": null
    }
  ],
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

One repair can recover a format failure. A second request adds cost and may fail too.

## Security Considerations

Regenerate from bounded original input with a fixed instruction. Preserve deadline and request limits.

## Performance Considerations

The fixture records the failed first step and a successful second completion. Both contribute to usage.

## Common Mistakes

Allowing unlimited retries or reinserting arbitrary invalid output into System instructions broadens risk.

## When to Use

A specific output error can plausibly be corrected within a strict budget.

## When Not to Use

Results may have side effects or the failure indicates an invalid domain decision that needs review.
