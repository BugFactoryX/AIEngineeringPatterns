# Human Approval Before Tool Execution

**Available** · `human-approval-before-tool-execution`

## Problem Statement

A proposed reservation can change state even when its arguments pass validation.

## Technical Background

The approval port binds an explicit decision to the exact operation and SKU.

## Pattern Overview

The offline model proposes bounded synthetic inventory operations. A typed tool workflow applies policy before sharing a result or denial with the model.

## Architecture Diagram

```mermaid
flowchart LR
    A["ToolDemos"] --> B["ToolWorkflow"] --> C["ToolExecutionSession"] --> D["ToolApproval decision"]
```

## Implementation Walkthrough

The default run denies the reservation. Supply the documented approval only to authorize the synthetic in-memory operation.

## Relevant Source Files

- [ToolDemos.cs](../../src/AIEngineeringPatterns.Patterns/ToolCalling/ToolDemos.cs)
- [ToolWorkflow.cs](../../src/AIEngineeringPatterns.Core/Tools/ToolWorkflow.cs)
- [ToolExecutionSession.cs](../../src/AIEngineeringPatterns.Core/Tools/ToolExecutionSession.cs)
- [ToolApproval.cs](../../src/AIEngineeringPatterns.Core/Tools/ToolApproval.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Human Approval Before Tool Execution** under **Tool Calling** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run human-approval-before-tool-execution --json
```

The default command shows denial. Add `--approve-tool simulate_reservation:KIT-1042` to approve the exact in-memory simulation.

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "No reservation was made because the operation was not approved.",
  "tools": {
    "calls": 1,
    "attemptedExecutions": 0,
    "events": [
      {
        "callId": "call-reserve",
        "toolName": "simulate_reservation",
        "arguments": {
          "sku": "KIT-1042"
        },
        "validation": "valid",
        "status": "rejected",
        "approval": "denied",
        "problem": {
          "code": "toolApprovalDenied"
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

Explicit review preserves caller control. It interrupts unattended progress.

## Security Considerations

Deny by default and bind the approval to the proposed operation and target.

## Performance Considerations

Waiting for a human consumes the shared run time. The approved simulation is local.

## Common Mistakes

Treating one approval as permission for all future SKUs broadens authority.

## When to Use

A potentially consequential tool operation needs case-by-case authorization.

## When Not to Use

An approved read requires no additional decision or the operation is never exposed.
