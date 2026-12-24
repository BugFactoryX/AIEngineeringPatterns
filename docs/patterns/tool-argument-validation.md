# Tool Argument Validation

**Available** · `tool-argument-validation`

## Problem Statement

A model can emit a numeric SKU where the tool requires a string with a known shape.

## Technical Background

A JSON Schema check applies to the proposal before typed mapping and any tool call.

## Pattern Overview

The offline model proposes bounded synthetic inventory operations. A typed tool workflow applies policy before sharing a result or denial with the model.

## Architecture Diagram

```mermaid
flowchart LR
    A["ToolDemos"] --> B["ToolWorkflow"] --> C["ToolExecutionSession"]
```

## Implementation Walkthrough

Observe a numeric SKU from the fixture, a failed validation event and zero attempted tool executions.

## Relevant Source Files

- [ToolDemos.cs](../../src/AIEngineeringPatterns.Patterns/ToolCalling/ToolDemos.cs)
- [ToolWorkflow.cs](../../src/AIEngineeringPatterns.Core/Tools/ToolWorkflow.cs)
- [ToolExecutionSession.cs](../../src/AIEngineeringPatterns.Core/Tools/ToolExecutionSession.cs)
- [product-request.json](../../src/AIEngineeringPatterns.Patterns/ToolCalling/Schemas/product-request.json)
- [SyntheticInventory.cs](../../src/AIEngineeringPatterns.Patterns/ToolCalling/SyntheticInventory.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Tool Argument Validation** under **Tool Calling** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run tool-argument-validation --json
```

Use `docs tool-argument-validation` in the same CLI to read the packaged guide.

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "The tool did not run because its arguments failed validation.",
  "tools": {
    "calls": 1,
    "attemptedExecutions": 0,
    "events": [
      {
        "callId": "call-invalid-arguments",
        "toolName": "lookup_product",
        "arguments": null,
        "validation": "rejected",
        "status": "rejected",
        "approval": "notRequested",
        "problem": {
          "code": "invalidToolArguments"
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

Early rejection protects the handler and yields a clear diagnostic. A schema needs maintenance alongside the handler.

## Security Considerations

Do not infer authorization from a schema pass. Check resource scope separately.

## Performance Considerations

Local validation fails before system work and preserves the request deadline.

## Common Mistakes

Coercing numeric identifiers changes input semantics and can bypass the intended boundary.

## When to Use

An external proposal must be safe to map into a typed call.

## When Not to Use

Every argument is already a verified typed application value and the boundary is entirely internal.
