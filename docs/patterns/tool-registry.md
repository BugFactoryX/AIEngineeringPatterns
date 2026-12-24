# Tool Registry

**Available** · `tool-registry`

## Problem Statement

A model's tool name must resolve to one executable definition and policy.

## Technical Background

ToolRegistry owns declared names, argument and result contracts, and dispatch metadata.

## Pattern Overview

The offline model proposes bounded synthetic inventory operations. A typed tool workflow applies policy before sharing a result or denial with the model.

## Architecture Diagram

```mermaid
flowchart LR
    A["ToolDemos"] --> B["ToolWorkflow"] --> C["ToolExecutionSession"] --> D["ToolRegistry"]
```

## Implementation Walkthrough

Resolve lookup_product against the registered local inventory definition before execution.

## Relevant Source Files

- [ToolDemos.cs](../../src/AIEngineeringPatterns.Patterns/ToolCalling/ToolDemos.cs)
- [ToolWorkflow.cs](../../src/AIEngineeringPatterns.Core/Tools/ToolWorkflow.cs)
- [ToolExecutionSession.cs](../../src/AIEngineeringPatterns.Core/Tools/ToolExecutionSession.cs)
- [ToolRegistry.cs](../../src/AIEngineeringPatterns.Core/Tools/ToolRegistry.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Tool Registry** under **Tool Calling** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run tool-registry --json
```

Use `docs tool-registry` in the same CLI to read the packaged guide.

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "KIT-1042 is the starter kit, with 12 sellable units.",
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

Stable names support discoverability and testing. Registering more tools broadens the policy surface.

## Security Considerations

Treat the registry as a known offer source and apply narrower run authorization at execution.

## Performance Considerations

Name resolution is local and is small compared with model or tool work.

## Common Mistakes

Putting arbitrary dynamic method names from the model directly into reflection bypasses the allowlist.

## When to Use

Several capabilities need consistent discovery and dispatch.

## When Not to Use

One fixed operation is invoked entirely by application logic.
