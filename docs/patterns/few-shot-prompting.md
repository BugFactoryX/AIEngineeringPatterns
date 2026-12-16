# Few-Shot Prompting

**Available** · `few-shot-prompting`

## Problem Statement

Labels can be ambiguous until a model sees representative examples.

## Technical Background

Few-shot prompting puts example User and Assistant turns before the final User ticket.

## Pattern Overview

Run the synthetic support ticket through the selected input layout. The deterministic provider matches the bounded lesson input and the runtime reports its result.

## Architecture Diagram

```mermaid
flowchart LR
    A["PromptDemos"] --> B["ChatMessage sequence"] --> C["PatternExecutionEngine"] --> D["IChatProvider"]
```

## Implementation Walkthrough

Classify a delayed shipment after a billing example and a technical example. Compare inputRoles with Zero-Shot Prompting.

## Relevant Source Files

- [PromptDemos.cs](../../src/AIEngineeringPatterns.Patterns/PromptEngineering/PromptDemos.cs)
- [ChatContracts.cs](../../src/AIEngineeringPatterns.Core/Runtime/ChatContracts.cs)
- [DeterministicMockProvider.cs](../../src/AIEngineeringPatterns.Patterns/LlmIntegration/DeterministicMockProvider.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Few-Shot Prompting** under **Prompt Engineering** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run few-shot-prompting --json
```

Use `docs few-shot-prompting` in the same CLI to read the packaged guide.

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "delivery",
  "steps": [
    {
      "stage": "few-shot",
      "promptRevision": "v2"
    }
  ],
  "inputRoles": [
    "system",
    "user",
    "assistant",
    "user",
    "assistant",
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

Concrete examples show label semantics. They add input and can bias a model toward selected cases.

## Security Considerations

Use synthetic examples with no customer details and make label examples application-owned.

## Performance Considerations

Two demonstrations add four message turns before the actual ticket.

## Common Mistakes

Using examples that silently contradict the System policy can make comparison results hard to explain.

## When to Use

The classification policy is easier to show with examples.

## When Not to Use

Labels are already unambiguous or a narrow token budget makes examples impractical.
