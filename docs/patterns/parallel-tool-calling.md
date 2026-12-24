# Parallel Tool Calling

**Available** · `parallel-tool-calling`

## Problem Statement

Two unrelated inventory reads can otherwise block each other.

## Technical Background

The workflow executes eligible read-only calls concurrently and preserves proposal order in its observations.

## Pattern Overview

The offline model proposes bounded synthetic inventory operations. A typed tool workflow applies policy before sharing a result or denial with the model.

## Architecture Diagram

```mermaid
flowchart LR
    A["ToolDemos"] --> B["ToolWorkflow"] --> C["ToolExecutionSession"]
```

## Implementation Walkthrough

The model offers two SKU lookups in one turn. Run both within the parallel cap and return the results correlated to each call.

## Relevant Source Files

- [ToolDemos.cs](../../src/AIEngineeringPatterns.Patterns/ToolCalling/ToolDemos.cs)
- [ToolWorkflow.cs](../../src/AIEngineeringPatterns.Core/Tools/ToolWorkflow.cs)
- [ToolExecutionSession.cs](../../src/AIEngineeringPatterns.Core/Tools/ToolExecutionSession.cs)
- [SyntheticInventory.cs](../../src/AIEngineeringPatterns.Patterns/ToolCalling/SyntheticInventory.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Parallel Tool Calling** under **Tool Calling** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run parallel-tool-calling --json
```

Use `docs parallel-tool-calling` in the same CLI to read the packaged guide.

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "KIT-1042 has 12 sellable units and KIT-2084 has 7.",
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

Concurrency can reduce wait time. Shared external state makes the safety analysis harder.

## Security Considerations

Run only eligible reads together and apply argument and access checks to each proposal.

## Performance Considerations

The bounds apply to calls, parallelism and the run deadline. Compare the call count separately from elapsed time.

## Common Mistakes

Running writes in parallel just because the model proposed them together can introduce races.

## When to Use

Several independent reads share the same deadline.

## When Not to Use

Operation order matters or tool effects can conflict.
