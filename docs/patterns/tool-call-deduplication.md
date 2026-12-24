# Tool Call Deduplication

**Available** · `tool-call-deduplication`

## Problem Statement

Equivalent proposals with distinct IDs can repeat tool work.

## Technical Background

The execution session canonicalizes validated arguments and keys equivalent operations within the run.

## Pattern Overview

The offline model proposes bounded synthetic inventory operations. A typed tool workflow applies policy before sharing a result or denial with the model.

## Architecture Diagram

```mermaid
flowchart LR
    A["ToolDemos"] --> B["ToolWorkflow"] --> C["ToolExecutionSession"]
```

## Implementation Walkthrough

Observe two call IDs with equivalent arguments, one actual dispatch and separate correlated results.

## Relevant Source Files

- [ToolDemos.cs](../../src/AIEngineeringPatterns.Patterns/ToolCalling/ToolDemos.cs)
- [ToolWorkflow.cs](../../src/AIEngineeringPatterns.Core/Tools/ToolWorkflow.cs)
- [ToolExecutionSession.cs](../../src/AIEngineeringPatterns.Core/Tools/ToolExecutionSession.cs)
- [SyntheticInventory.cs](../../src/AIEngineeringPatterns.Patterns/ToolCalling/SyntheticInventory.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Tool Call Deduplication** under **Tool Calling** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run tool-call-deduplication --json
```

Use `docs tool-call-deduplication` in the same CLI to read the packaged guide.

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "The starter kit KIT-1042 has 12 sellable units.",
  "tools": {
    "calls": 2,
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
      },
      {
        "callId": "call-duplicate",
        "toolName": "lookup_product",
        "arguments": {
          "sku": "KIT-1042"
        },
        "validation": "valid",
        "status": "deduplicated",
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

Deduplication avoids redundant execution. A key must reflect every argument that changes meaning.

## Security Considerations

Keep deduplication scoped to a run and preserve permission checks for each proposal.

## Performance Considerations

A small canonicalization cost can avoid one tool operation in this fixture.

## Common Mistakes

Using only the tool name as a deduplication key merges distinct requests.

## When to Use

Repeated equivalent reads are expected within a model turn or run.

## When Not to Use

Each call is intentionally a distinct action or policy requires isolated processing.
