# Tool Execution Authorization

**Available** · `tool-execution-authorization`

## Problem Statement

A valid lookup request can target inventory outside the current access scope.

## Technical Background

ToolExecutionSession checks the operation and argument scope after schema validation.

## Pattern Overview

The offline model proposes bounded synthetic inventory operations. A typed tool workflow applies policy before sharing a result or denial with the model.

## Architecture Diagram

```mermaid
flowchart LR
    A["ToolDemos"] --> B["ToolWorkflow"] --> C["ToolExecutionSession"]
```

## Implementation Walkthrough

Propose the known KIT-2084 against a run that permits a different SKU. Observe denial with zero executions.

## Relevant Source Files

- [ToolDemos.cs](../../src/AIEngineeringPatterns.Patterns/ToolCalling/ToolDemos.cs)
- [ToolWorkflow.cs](../../src/AIEngineeringPatterns.Core/Tools/ToolWorkflow.cs)
- [ToolExecutionSession.cs](../../src/AIEngineeringPatterns.Core/Tools/ToolExecutionSession.cs)
- [SyntheticInventory.cs](../../src/AIEngineeringPatterns.Patterns/ToolCalling/SyntheticInventory.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Tool Execution Authorization** under **Tool Calling** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run tool-execution-authorization --json
```

Use `docs tool-execution-authorization` in the same CLI to read the packaged guide.

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "The tool did not run because KIT-2084 is outside this run's scope.",
  "tools": {
    "calls": 1,
    "attemptedExecutions": 0,
    "events": [
      {
        "callId": "call-companion",
        "toolName": "lookup_product",
        "arguments": {
          "sku": "KIT-2084"
        },
        "validation": "valid",
        "status": "rejected",
        "problem": {
          "code": "toolNotAllowed"
        },
        "attempts": []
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

Authorization distinguishes an acceptable shape from permitted access. Each resource scope needs clear policy.

## Security Considerations

Default to denial and resolve scope using host-owned policy and caller identity.

## Performance Considerations

Rejection precedes dispatch and avoids tool backend work.

## Common Mistakes

Checking only the tool name permits valid calls against unintended resources.

## When to Use

One registered capability serves multiple resource boundaries.

## When Not to Use

The operation is never exposed to model or external callers and is invoked within a trusted scope.
