# Prompt Composition

**Available** · `prompt-composition`

## Problem Statement

Putting the role, task and constraint into every ticket prompt duplicates policy.

## Technical Background

PromptDemos joins the reusable instruction blocks while preserving separate message roles.

## Pattern Overview

Run the synthetic support ticket through the selected input layout. The deterministic provider matches the bounded lesson input and the runtime reports its result.

## Architecture Diagram

```mermaid
flowchart LR
    A["PromptDemos"] --> B["ChatMessage sequence"] --> C["PatternExecutionEngine"] --> D["IChatProvider"]
```

## Implementation Walkthrough

Join the role, task, and response constraint as reusable instruction blocks. The ticket stays in a separate User message.

## Relevant Source Files

- [PromptDemos.cs](../../src/AIEngineeringPatterns.Patterns/PromptEngineering/PromptDemos.cs)
- [ChatContracts.cs](../../src/AIEngineeringPatterns.Core/Runtime/ChatContracts.cs)
- [DeterministicMockProvider.cs](../../src/AIEngineeringPatterns.Patterns/LlmIntegration/DeterministicMockProvider.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Prompt Composition** under **Prompt Engineering** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run prompt-composition --json
```

Use `docs prompt-composition` in the same CLI to read the packaged guide.

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "We are checking the tracking delay for order ORD-1042.",
  "steps": [
    {
      "stage": "composed-prompt",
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

A shared block can improve multiple prompts. As blocks accumulate, conflicting instructions can become hard to find.

## Security Considerations

Compose instruction blocks from application-owned content. Ticket text belongs in the user-facing input.

## Performance Considerations

Combined blocks consume input tokens. Measure the final message rather than each block alone.

## Common Mistakes

Concatenating the ticket into the instruction block loses the role boundary.

## When to Use

Several lessons reuse the same role or response convention.

## When Not to Use

A short fixed instruction with no reusable parts is already easier to read.
