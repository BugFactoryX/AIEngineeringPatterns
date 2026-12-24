# JSON Schema Validation

**Available** · `json-schema-validation`

## Problem Statement

Valid JSON can omit priority or encode it with the wrong type.

## Technical Background

The packaged JSON Schema describes required properties, allowed labels and the expected value types.

## Pattern Overview

The ticket route lesson sends the model a bounded request, then applies the selected local output checks and exposes the outcome.

## Architecture Diagram

```mermaid
flowchart LR
    A["StructuredDemos"] --> B["IChatProvider response"] --> C["TicketOutput"]
```

## Implementation Walkthrough

Parse the response, validate it against the ticket route schema, and inspect the validated fields. Use Invalid Output Recovery to see a rejected type.

## Relevant Source Files

- [StructuredDemos.cs](../../src/AIEngineeringPatterns.Patterns/StructuredOutput/StructuredDemos.cs)
- [TicketOutput.cs](../../src/AIEngineeringPatterns.Patterns/StructuredOutput/TicketOutput.cs)
- [ticket-route.json](../../src/AIEngineeringPatterns.Patterns/StructuredOutput/Schemas/ticket-route.json)
- [PatternWorkflow.cs](../../src/AIEngineeringPatterns.Core/Runtime/PatternWorkflow.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **JSON Schema Validation** under **Structured Output** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run json-schema-validation --json
```

Use `docs json-schema-validation` in the same CLI to read the packaged guide.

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

The schema makes structural requirements executable. Relationships backed by domain data require another layer.

## Security Considerations

Load the schema from the repository-owned package. Enforce the response character limit before local parsing and schema evaluation.

## Performance Considerations

Schema evaluation adds work after parsing and before typed use.

## Common Mistakes

Writing an example JSON object without constraints on required fields is insufficient validation.

## When to Use

Conformance to a reusable document structure matters.

## When Not to Use

The acceptance criteria depend mainly on authorization or external state.
