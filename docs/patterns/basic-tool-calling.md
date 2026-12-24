# Basic Tool Calling

**Available** · `basic-tool-calling`

## Problem Statement

Inventory answers need current catalog facts beyond a text model's instructions.

## Technical Background

A tool declaration is an offer. The provider returns a proposal and the host decides whether to execute it.

## Pattern Overview

The offline model proposes bounded synthetic inventory operations. A typed tool workflow applies policy before sharing a result or denial with the model.

## Architecture Diagram

```mermaid
flowchart LR
    A["ToolDemos"] --> B["ToolWorkflow"] --> C["ToolExecutionSession"]
```

## Implementation Walkthrough

Resolve the synthetic SKU, validate and execute the read, correlate the result, then ask for the final model answer.

## Relevant Source Files

- [ToolDemos.cs](../../src/AIEngineeringPatterns.Patterns/ToolCalling/ToolDemos.cs)
- [ToolWorkflow.cs](../../src/AIEngineeringPatterns.Core/Tools/ToolWorkflow.cs)
- [ToolExecutionSession.cs](../../src/AIEngineeringPatterns.Core/Tools/ToolExecutionSession.cs)
- [SyntheticInventory.cs](../../src/AIEngineeringPatterns.Patterns/ToolCalling/SyntheticInventory.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Basic Tool Calling** under **Tool Calling** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run basic-tool-calling --json
```

Use `docs basic-tool-calling` in the same CLI to read the packaged guide.

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "The starter kit KIT-1042 has 12 sellable units.",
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

The model can use application-owned facts. The host must maintain a tool protocol and policy.

## Security Considerations

Keep the tool allowlist narrow and validate the model's arguments before dispatch.

## Performance Considerations

One tool iteration adds an execution and a subsequent model turn.

## Common Mistakes

Giving the model a direct function reference removes the host's decision boundary.

## When to Use

A bounded catalog lookup can ground a model answer.

## When Not to Use

A deterministic application handler already knows when and how to query the catalog.
