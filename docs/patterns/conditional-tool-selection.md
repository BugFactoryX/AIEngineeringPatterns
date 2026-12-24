# Conditional Tool Selection

**Available** · `conditional-tool-selection`

## Problem Statement

A safe answer sometimes needs no tool while a stock question needs a lookup.

## Technical Background

The model can choose a direct answer or propose a policy-controlled catalog read based on the input.

## Pattern Overview

The offline model proposes bounded synthetic inventory operations. A typed tool workflow applies policy before sharing a result or denial with the model.

## Architecture Diagram

```mermaid
flowchart LR
    A["ToolDemos"] --> B["ToolWorkflow"] --> C["ToolExecutionSession"]
```

## Implementation Walkthrough

The synthetic stock question takes the lookup branch. Contrast a direct model response in the workflow tests.

## Relevant Source Files

- [ToolDemos.cs](../../src/AIEngineeringPatterns.Patterns/ToolCalling/ToolDemos.cs)
- [ToolWorkflow.cs](../../src/AIEngineeringPatterns.Core/Tools/ToolWorkflow.cs)
- [ToolExecutionSession.cs](../../src/AIEngineeringPatterns.Core/Tools/ToolExecutionSession.cs)
- [SyntheticInventory.cs](../../src/AIEngineeringPatterns.Patterns/ToolCalling/SyntheticInventory.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Conditional Tool Selection** under **Tool Calling** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run conditional-tool-selection --json
```

Use `docs conditional-tool-selection` in the same CLI to read the packaged guide.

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

Optional tools avoid needless calls. The branch depends on model behavior.

## Security Considerations

The host defines eligibility and permission for any proposal the model returns.

## Performance Considerations

The lookup branch adds a tool round. The direct answer can finish on the first response.

## Common Mistakes

Requiring a tool call on every turn adds unnecessary work and privileges.

## When to Use

A user question has a mix of direct and fact-dependent cases.

## When Not to Use

Every request must run a particular deterministic check.
