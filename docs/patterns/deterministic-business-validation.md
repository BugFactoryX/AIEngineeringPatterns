# Deterministic Business Validation

**Available** · `deterministic-business-validation`

## Problem Statement

A schema can permit a known priority label used on the wrong category or order.

## Technical Background

Domain validation compares schema-valid values against the synthetic order facts and category policy.

## Pattern Overview

The ticket route lesson sends the model a bounded request, then applies the selected local output checks and exposes the outcome.

## Architecture Diagram

```mermaid
flowchart LR
    A["StructuredDemos"] --> B["IChatProvider response"] --> C["TicketOutput"]
```

## Implementation Walkthrough

Check coherence between category, order reference and urgency. Keep failure handling at a distinct validation step.

## Relevant Source Files

- [StructuredDemos.cs](../../src/AIEngineeringPatterns.Patterns/StructuredOutput/StructuredDemos.cs)
- [TicketOutput.cs](../../src/AIEngineeringPatterns.Patterns/StructuredOutput/TicketOutput.cs)
- [ticket-route.json](../../src/AIEngineeringPatterns.Patterns/StructuredOutput/Schemas/ticket-route.json)
- [PatternWorkflow.cs](../../src/AIEngineeringPatterns.Core/Runtime/PatternWorkflow.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Deterministic Business Validation** under **Structured Output** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run deterministic-business-validation --json
```

Use `docs deterministic-business-validation` in the same CLI to read the packaged guide.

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

Business acceptance becomes reproducible. Rule changes require explicit updates to the oracle.

## Security Considerations

Use trusted order facts and deny unresolved or incompatible decisions before dispatch.

## Performance Considerations

Local reference checks are bounded for the synthetic records.

## Common Mistakes

Asking the model to confirm its own result leaves the same untrusted party as the validator.

## When to Use

A production rule can be expressed with application-owned state and logic.

## When Not to Use

Acceptance depends on open-ended judgment without an agreed deterministic rule.
