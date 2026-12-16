# Prompt Template

**Available** · `prompt-template`

## Problem Statement

Repeated order updates need stable instructions while order values change.

## Technical Background

PromptTemplate binds named placeholders to values and rejects malformed, missing, or unused slots.

## Pattern Overview

Run the synthetic support ticket through the selected input layout. The deterministic provider matches the bounded lesson input and the runtime reports its result.

## Architecture Diagram

```mermaid
flowchart LR
    A["PromptDemos"] --> B["PromptTemplate"] --> C["PatternExecutionEngine"] --> D["IChatProvider"]
```

## Implementation Walkthrough

Render the order and shipping status into named slots in a reusable template. Each value is substituted once, so braces in a value stay literal.

## Relevant Source Files

- [PromptDemos.cs](../../src/AIEngineeringPatterns.Patterns/PromptEngineering/PromptDemos.cs)
- [PromptTemplate.cs](../../src/AIEngineeringPatterns.Patterns/PromptEngineering/PromptTemplate.cs)
- [DeterministicMockProvider.cs](../../src/AIEngineeringPatterns.Patterns/LlmIntegration/DeterministicMockProvider.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Prompt Template** under **Prompt Engineering** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run prompt-template --json
```

Use `docs prompt-template` in the same CLI to read the packaged guide.

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "Order ORD-1042 is awaiting carrier pickup.",
  "steps": [
    {
      "stage": "rendered-template",
      "promptRevision": "v1"
    }
  ],
  "inputRoles": [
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

Named slots make reuse explicit. Contract changes require updating the value map.

## Security Considerations

Keep template text trusted and keep untrusted order data in the User message.

## Performance Considerations

Rendering scans a bounded template before the only model request.

## Common Mistakes

Performing a second substitution pass can interpret placeholder syntax embedded in a value.

## When to Use

Render a known message shape with changing scalar values.

## When Not to Use

The task requires composing independent instruction policies or validating generated fields.
