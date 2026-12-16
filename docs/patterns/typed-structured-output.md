# Typed Structured Output

**Available** · `typed-structured-output`

## Problem Statement

Using loose object properties throughout business code can defer errors into dispatch.

## Technical Background

JSON Schema validation comes before deserialization to the C# ticket route representation.

## Pattern Overview

The ticket route lesson sends the model a bounded request, then applies the selected local output checks and exposes the outcome.

## Architecture Diagram

```mermaid
flowchart LR
    A["StructuredDemos"] --> B["IChatProvider response"] --> C["TicketOutput"] --> D["TicketRoute"]
```

## Implementation Walkthrough

Validate the ticket object, map the category and priority to typed fields, and read the reference as part of the structured result.

## Relevant Source Files

- [StructuredDemos.cs](../../src/AIEngineeringPatterns.Patterns/StructuredOutput/StructuredDemos.cs)
- [TicketOutput.cs](../../src/AIEngineeringPatterns.Patterns/StructuredOutput/TicketOutput.cs)
- [ticket-route.json](../../src/AIEngineeringPatterns.Patterns/StructuredOutput/Schemas/ticket-route.json)
- [PatternWorkflow.cs](../../src/AIEngineeringPatterns.Core/Runtime/PatternWorkflow.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Typed Structured Output** under **Structured Output** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run typed-structured-output --json
```

Use `docs typed-structured-output` in the same CLI to read the packaged guide.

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

Typed fields make allowed operations visible in C#. The wire schema and DTO need coordinated changes.

## Security Considerations

Validate the complete JSON object first. Deserialization alone cannot establish domain validity.

## Performance Considerations

The fixture makes one request and runs local schema and mapping stages.

## Common Mistakes

Deserializing an external response straight into a DTO can silently accept defaults or omit required fields.

## When to Use

An application component uses validated structured values across method boundaries.

## When Not to Use

The payload remains openly shaped display data with no typed consumer.
