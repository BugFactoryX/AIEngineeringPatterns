# Zero-Shot Prompting

**Available** · `zero-shot-prompting`

## Problem Statement

Sending a sample conversation with every classification request adds context for simple label sets.

## Technical Background

Zero-shot prompting relies on a System instruction and the actual User ticket without example messages.

## Pattern Overview

Run the synthetic support ticket through the selected input layout. The deterministic provider matches the bounded lesson input and the runtime reports its result.

## Architecture Diagram

```mermaid
flowchart LR
    A["PromptDemos"] --> B["ChatMessage sequence"] --> C["PatternExecutionEngine"] --> D["IChatProvider"]
```

## Implementation Walkthrough

Classify the same delayed shipment as the few-shot fixture. Compare roles before comparing any output.

## Relevant Source Files

- [PromptDemos.cs](../../src/AIEngineeringPatterns.Patterns/PromptEngineering/PromptDemos.cs)
- [ChatContracts.cs](../../src/AIEngineeringPatterns.Core/Runtime/ChatContracts.cs)
- [DeterministicMockProvider.cs](../../src/AIEngineeringPatterns.Patterns/LlmIntegration/DeterministicMockProvider.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Zero-Shot Prompting** under **Prompt Engineering** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run zero-shot-prompting --json
```

Use `docs zero-shot-prompting` in the same CLI to read the packaged guide.

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "delivery",
  "steps": [
    {
      "stage": "zero-shot",
      "promptRevision": "v2"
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

The message is short and easy to maintain. Ambiguous label boundaries remain underspecified.

## Security Considerations

Use the same output controls as for a few-shot prompt. A small prompt can still receive hostile input.

## Performance Considerations

The run sends one completion and has fewer input roles than the few-shot variant.

## Common Mistakes

Using one matching fixture answer to claim equivalent live quality exceeds the evidence.

## When to Use

A task has clear labels and a compact instruction.

## When Not to Use

Typical edge cases require concrete examples to explain the expected label.
