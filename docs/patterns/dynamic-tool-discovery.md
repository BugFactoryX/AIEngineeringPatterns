# Dynamic Tool Discovery

**Available** · `dynamic-tool-discovery`

## Problem Statement

A static full tool list exposes operations that the current task cannot use.

## Technical Background

ToolRegistry discovers known definitions within the active run scope.

## Pattern Overview

The offline model proposes bounded synthetic inventory operations. A typed tool workflow applies policy before sharing a result or denial with the model.

## Architecture Diagram

```mermaid
flowchart LR
    A["ToolDemos"] --> B["ToolWorkflow"] --> C["ToolExecutionSession"] --> D["ToolRegistry"]
```

## Implementation Walkthrough

Offer only tools matching the lesson's catalog-read scope. Inspect the selected name and final lookup result.

## Relevant Source Files

- [ToolDemos.cs](../../src/AIEngineeringPatterns.Patterns/ToolCalling/ToolDemos.cs)
- [ToolWorkflow.cs](../../src/AIEngineeringPatterns.Core/Tools/ToolWorkflow.cs)
- [ToolExecutionSession.cs](../../src/AIEngineeringPatterns.Core/Tools/ToolExecutionSession.cs)
- [ToolRegistry.cs](../../src/AIEngineeringPatterns.Core/Tools/ToolRegistry.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Dynamic Tool Discovery** under **Tool Calling** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run dynamic-tool-discovery --json
```

Use `docs dynamic-tool-discovery` in the same CLI to read the packaged guide.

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

A reduced offer saves context and narrows exposure. Discovery rules must agree with execution controls.

## Security Considerations

An offer is advisory. Repeat scope checks immediately before dispatch.

## Performance Considerations

Smaller offers reduce tool declaration input size. Local discovery is bounded by the registry.

## Common Mistakes

Equating discovery with permission to execute omits a critical check.

## When to Use

Each user or scenario should see a different approved capability subset.

## When Not to Use

The application uses a single unconditional operation with no discovery requirements.
