# System Prompt Separation

**Available** · `system-prompt-separation`

## Problem Statement

Support tickets can include instruction-like text alongside the information to summarize.

## Technical Background

Ordered ChatMessage roles let the provider distinguish its System policy from User data.

## Pattern Overview

Run the synthetic support ticket through the selected input layout. The deterministic provider matches the bounded lesson input and the runtime reports its result.

## Architecture Diagram

```mermaid
flowchart LR
    A["PromptDemos"] --> B["ChatMessage sequence"] --> C["PatternExecutionEngine"] --> D["IChatProvider"]
```

## Implementation Walkthrough

Use the application policy in a System message and supply the ticket with its instruction-like note as User data. The fixture answers with the ticket topic.

## Relevant Source Files

- [PromptDemos.cs](../../src/AIEngineeringPatterns.Patterns/PromptEngineering/PromptDemos.cs)
- [ChatContracts.cs](../../src/AIEngineeringPatterns.Core/Runtime/ChatContracts.cs)
- [DeterministicMockProvider.cs](../../src/AIEngineeringPatterns.Patterns/LlmIntegration/DeterministicMockProvider.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **System Prompt Separation** under **Prompt Engineering** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run system-prompt-separation --json
```

Use `docs system-prompt-separation` in the same CLI to read the packaged guide.

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "Delayed shipment tracking.",
  "steps": [
    {
      "stage": "separate-roles",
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

Role separation makes instruction ownership explicit. Provider behavior can still vary.

## Security Considerations

Treat the ticket as untrusted. Enforce consequential operations and output constraints in application code.

## Performance Considerations

The additional System message is small and counts toward the input budget.

## Common Mistakes

Assuming that message roles alone guarantee instruction adherence leaves an authorization gap.

## When to Use

Submit untrusted ticket text under application-owned instructions.

## When Not to Use

Application code can extract the needed value directly with deterministic parsing.
