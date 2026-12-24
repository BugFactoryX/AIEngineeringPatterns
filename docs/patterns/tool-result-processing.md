# Tool Result Processing

**Available** · `tool-result-processing`

## Problem Statement

A raw inventory record can contain values irrelevant to the answer.

## Technical Background

The tool maps a typed record to a narrow public payload and validates the outbound representation.

## Pattern Overview

The offline model proposes bounded synthetic inventory operations. A typed tool workflow applies policy before sharing a result or denial with the model.

## Architecture Diagram

```mermaid
flowchart LR
    A["ToolDemos"] --> B["ToolWorkflow"] --> C["ToolExecutionSession"] --> D["SyntheticInventory result"]
```

## Implementation Walkthrough

Project the inventory record to sellable stock. Send only the validated result through the tool-response channel.

## Relevant Source Files

- [ToolDemos.cs](../../src/AIEngineeringPatterns.Patterns/ToolCalling/ToolDemos.cs)
- [ToolWorkflow.cs](../../src/AIEngineeringPatterns.Core/Tools/ToolWorkflow.cs)
- [ToolExecutionSession.cs](../../src/AIEngineeringPatterns.Core/Tools/ToolExecutionSession.cs)
- [product-summary.json](../../src/AIEngineeringPatterns.Patterns/ToolCalling/Schemas/product-summary.json)
- [SyntheticInventory.cs](../../src/AIEngineeringPatterns.Patterns/ToolCalling/SyntheticInventory.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Tool Result Processing** under **Tool Calling** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run tool-result-processing --json
```

Use `docs tool-result-processing` in the same CLI to read the packaged guide.

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "There are 12 sellable units.",
  "tools": {
    "calls": 1,
    "attemptedExecutions": 1,
    "events": [
      {
        "callId": "call-primary",
        "toolName": "lookup_product",
        "arguments": {
          "sku": "KIT-1042"
        },
        "validation": "valid",
        "status": "succeeded",
        "result": {
          "sellable": 12
        },
        "attempts": [
          {
            "number": 1,
            "status": "succeeded"
          }
        ]
      }
    ]
  }
}
```

## Testing

The pattern tests exercise the synthetic model proposals and answers. The policy tests cover rejected arguments, scope, repeated calls, retry and cancellation.

```sh
dotnet test AIEngineeringPatterns.slnx -c Release --no-build --filter "FullyQualifiedName~ToolPatternTests|FullyQualifiedName~ToolPolicyTests"
```

[ToolPatternTests.cs](../../tests/AIEngineeringPatterns.Tests/ToolCalling/ToolPatternTests.cs) · [ToolPolicyTests.cs](../../tests/AIEngineeringPatterns.Tests/ToolCalling/ToolPolicyTests.cs)

## Advantages and Disadvantages

Narrow responses limit context and exposure. They require a documented result contract.

## Security Considerations

Treat tool results as data and redact or omit fields unnecessary for reasoning.

## Performance Considerations

Smaller tool payloads use fewer input tokens on the next model turn.

## Common Mistakes

Passing internal records or exception text directly to the model leaks tool details.

## When to Use

A model needs selected output fields from an operation.

## When Not to Use

A deterministic consumer needs the complete trusted internal record outside the model workflow.
