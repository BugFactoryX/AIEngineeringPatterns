# JSON Output

**Available** · `json-output`

## Problem Statement

A free-text classification is inconvenient for a consumer expecting fields.

## Technical Background

The declared JSON object capability requests a machine-readable object. A local parser still validates the root shape.

## Pattern Overview

The ticket route lesson sends the model a bounded request, then applies the selected local output checks and exposes the outcome.

## Architecture Diagram

```mermaid
flowchart LR
    A["StructuredDemos"] --> B["IChatProvider response"] --> C["TicketOutput"]
```

## Implementation Walkthrough

Request native JSON object mode, then parse the response as a single object. Inspect the returned ticket fields in the execution result.

## Relevant Source Files

- [StructuredDemos.cs](../../src/AIEngineeringPatterns.Patterns/StructuredOutput/StructuredDemos.cs)
- [TicketOutput.cs](../../src/AIEngineeringPatterns.Patterns/StructuredOutput/TicketOutput.cs)
- [ticket-route.json](../../src/AIEngineeringPatterns.Patterns/StructuredOutput/Schemas/ticket-route.json)
- [PatternWorkflow.cs](../../src/AIEngineeringPatterns.Core/Runtime/PatternWorkflow.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **JSON Output** under **Structured Output** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run json-output --json
```

Use `docs json-output` in the same CLI to read the packaged guide.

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

JSON object mode reduces envelope ambiguity. It places no business meaning on field values.

## Security Considerations

Only submit JSON mode to a model profile that declares it. Keep returned fields untrusted.

## Performance Considerations

One buffered call plus local parsing is enough for the fixture.

## Common Mistakes

Inferring that any JSON object matches the ticket schema confuses syntax with structure.

## When to Use

A consumer needs machine-readable output with a separately handled field contract.

## When Not to Use

The selected provider does not support JSON mode or the output is unstructured prose.
