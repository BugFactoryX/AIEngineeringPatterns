# Structured Instructions

**Available** · `structured-instructions`

## Problem Statement

Important response requirements can get lost in one instruction paragraph.

## Technical Background

Explicit sections give the task, constraints and response shape distinct positions in the System message.

## Pattern Overview

Run the synthetic support ticket through the selected input layout. The deterministic provider matches the bounded lesson input and the runtime reports its result.

## Architecture Diagram

```mermaid
flowchart LR
    A["PromptDemos"] --> B["ChatMessage sequence"] --> C["PatternExecutionEngine"] --> D["IChatProvider"]
```

## Implementation Walkthrough

Organize the instruction into Task, Rules, and Output sections. The fixture returns an action line with the order reference.

## Relevant Source Files

- [PromptDemos.cs](../../src/AIEngineeringPatterns.Patterns/PromptEngineering/PromptDemos.cs)
- [ChatContracts.cs](../../src/AIEngineeringPatterns.Core/Runtime/ChatContracts.cs)
- [DeterministicMockProvider.cs](../../src/AIEngineeringPatterns.Patterns/LlmIntegration/DeterministicMockProvider.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Structured Instructions** under **Prompt Engineering** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run structured-instructions --json
```

Use `docs structured-instructions` in the same CLI to read the packaged guide.

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "Next action: Check carrier tracking for ORD-1042.",
  "steps": [
    {
      "stage": "structured-instructions",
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

Sections make requirements easier to review. They add instruction text and rely on model adherence.

## Security Considerations

Treat the requested format as guidance and validate fields again where a consumer needs them.

## Performance Considerations

A single completion follows the assembled instruction. Each extra rule consumes input budget.

## Common Mistakes

Using a heading called Output as a substitute for application output validation leaves errors undetected.

## When to Use

A human needs predictable prose with a small set of explicit requirements.

## When Not to Use

A downstream program needs typed and schema-validated values.
