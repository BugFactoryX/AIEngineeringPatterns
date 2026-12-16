# Output Parsing

**Available** · `output-parsing`

## Problem Statement

Some providers return JSON inside a fenced block.

## Technical Background

The parser recognizes one strict envelope with a single JSON object inside it.

## Pattern Overview

The ticket route lesson sends the model a bounded request, then applies the selected local output checks and exposes the outcome.

## Architecture Diagram

```mermaid
flowchart LR
    A["StructuredDemos"] --> B["IChatProvider response"] --> C["TicketOutput"]
```

## Implementation Walkthrough

Read the fixture's single fenced JSON block, reject ambiguous envelopes and parse the interior JSON object.

## Relevant Source Files

- [StructuredDemos.cs](../../src/AIEngineeringPatterns.Patterns/StructuredOutput/StructuredDemos.cs)
- [TicketOutput.cs](../../src/AIEngineeringPatterns.Patterns/StructuredOutput/TicketOutput.cs)
- [ticket-route.json](../../src/AIEngineeringPatterns.Patterns/StructuredOutput/Schemas/ticket-route.json)
- [PatternWorkflow.cs](../../src/AIEngineeringPatterns.Core/Runtime/PatternWorkflow.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Output Parsing** under **Structured Output** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run output-parsing --json
```

Use `docs output-parsing` in the same CLI to read the packaged guide.

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "```json\n{\"category\":\"delivery\",\"priority\":\"standard\",\"reference\":\"ORD-1042\"}\n```",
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

A narrow parser supports a predictable fallback. Extra explanatory prose can cause rejection.

## Security Considerations

Reject surrounding content and duplicate names. Treat the extracted fields as external data.

## Performance Considerations

The bounded response is inspected before parsing. No repair request is made in this lesson.

## Common Mistakes

Searching for the first opening and last closing brace can accept unrelated or adversarial content.

## When to Use

The provider reliably uses one fenced response envelope.

## When Not to Use

The native schema mode can supply a tighter contract or multiple documents are expected.
