# Prompt Chaining

**Available** · `prompt-chaining`

## Problem Statement

An acknowledgement must refer to the order extracted from a support ticket.

## Technical Background

An ordered PatternWorkflow can validate one model result before forming the next model input.

## Pattern Overview

Run the synthetic support ticket through the selected input layout. The deterministic provider matches the bounded lesson input and the runtime reports its result.

## Architecture Diagram

```mermaid
flowchart LR
    A["PromptDemos"] --> B["PatternWorkflow"] --> C["PatternExecutionEngine"] --> D["IChatProvider"]
```

## Implementation Walkthrough

Extract and verify the ticket's order reference, then use it as JSON data in an acknowledgement request. The runtime applies the deadline and budgets to both calls.

## Relevant Source Files

- [PromptDemos.cs](../../src/AIEngineeringPatterns.Patterns/PromptEngineering/PromptDemos.cs)
- [PatternWorkflow.cs](../../src/AIEngineeringPatterns.Core/Runtime/PatternWorkflow.cs)
- [DeterministicMockProvider.cs](../../src/AIEngineeringPatterns.Patterns/LlmIntegration/DeterministicMockProvider.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Prompt Chaining** under **Prompt Engineering** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run prompt-chaining --json
```

Use `docs prompt-chaining` in the same CLI to read the packaged guide.

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "We will check the tracking update for ORD-1042.",
  "steps": [
    {
      "stage": "extract-reference",
      "promptRevision": "v1"
    },
    {
      "stage": "write-acknowledgement",
      "promptRevision": "v1"
    }
  ],
  "inputRoles": [
    "system",
    "user"
  ]
}
```

## Testing

The prompt tests inspect the message and revision evidence. The runtime tests exercise shared request and budget limits.

```sh
dotnet test AIEngineeringPatterns.slnx -c Release --no-build --filter "FullyQualifiedName~PromptPatternTests|FullyQualifiedName~ExecutionEngineTests"
```

[PromptPatternTests.cs](../../tests/AIEngineeringPatterns.Tests/PromptEngineering/PromptPatternTests.cs) · [ExecutionEngineTests.cs](../../tests/AIEngineeringPatterns.Tests/Runtime/ExecutionEngineTests.cs)

## Advantages and Disadvantages

An intermediate check localizes failures. The workflow adds latency and can stop after its first call.

## Security Considerations

Validate the reference before injecting it into a follow-up. Treat generated strings as untrusted.

## Performance Considerations

Two dependent requests run in sequence when extraction succeeds.

## Common Mistakes

Interpolating an unchecked first response into the second System prompt moves untrusted content into instructions.

## When to Use

A staged model task needs an explicit validation seam.

## When Not to Use

A deterministic parser and response template already implement the workflow.
