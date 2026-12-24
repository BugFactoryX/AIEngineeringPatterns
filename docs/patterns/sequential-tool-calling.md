# Sequential Tool Calling

**Available** · `sequential-tool-calling`

## Problem Statement

The accessory SKU is known only after the initial product lookup.

## Technical Background

The next round can depend on validated data from the previous tool response.

## Pattern Overview

The offline model proposes bounded synthetic inventory operations. A typed tool workflow applies policy before sharing a result or denial with the model.

## Architecture Diagram

```mermaid
flowchart LR
    A["ToolDemos"] --> B["ToolWorkflow"] --> C["ToolExecutionSession"]
```

## Implementation Walkthrough

Read the starter kit, derive the related SKU from that result and allow just that target on the next lookup.

## Relevant Source Files

- [ToolDemos.cs](../../src/AIEngineeringPatterns.Patterns/ToolCalling/ToolDemos.cs)
- [ToolWorkflow.cs](../../src/AIEngineeringPatterns.Core/Tools/ToolWorkflow.cs)
- [ToolExecutionSession.cs](../../src/AIEngineeringPatterns.Core/Tools/ToolExecutionSession.cs)
- [SyntheticInventory.cs](../../src/AIEngineeringPatterns.Patterns/ToolCalling/SyntheticInventory.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Sequential Tool Calling** under **Tool Calling** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run sequential-tool-calling --json
```

Use `docs sequential-tool-calling` in the same CLI to read the packaged guide.

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "The starter kit has 12 sellable units and its accessory kit has 7.",
  "tools": {
    "calls": 2,
    "attemptedExecutions": 2,
    "events": [
      {
        "callId": "call-primary",
        "toolName": "lookup_product",
        "arguments": {
          "sku": "KIT-1042"
        },
        "validation": "valid",
        "status": "succeeded",
        "attempts": [
          {
            "number": 1,
            "status": "succeeded"
          }
        ]
      },
      {
        "callId": "call-companion",
        "toolName": "lookup_product",
        "arguments": {
          "sku": "KIT-2084"
        },
        "validation": "valid",
        "status": "succeeded",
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

Later steps inherit verified context. Dependent round trips add latency.

## Security Considerations

Bind the second authorization to the validated prior result and reject a proposed target outside that scope.

## Performance Considerations

The two inventory lookups must complete in order. Each round consumes iteration budget.

## Common Mistakes

Preauthorizing any SKU in the second round loses the dependency's permission boundary.

## When to Use

Later tool arguments depend on a trusted earlier result.

## When Not to Use

The reads are independent and can safely run together.
