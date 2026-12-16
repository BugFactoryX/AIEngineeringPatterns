# Context Injection

**Available** · `context-injection`

## Problem Statement

The ticket alone does not carry the next tracking review time.

## Technical Background

Structured JSON can attach synthetic facts to the request as data with an explicit instruction on how to interpret them.

## Pattern Overview

Run the synthetic support ticket through the selected input layout. The deterministic provider matches the bounded lesson input and the runtime reports its result.

## Architecture Diagram

```mermaid
flowchart LR
    A["PromptDemos"] --> B["ChatMessage sequence"] --> C["PatternExecutionEngine"] --> D["IChatProvider"]
```

## Implementation Walkthrough

Add the tracking record to the question as JSON. The fixture uses the review time from that record.

## Relevant Source Files

- [PromptDemos.cs](../../src/AIEngineeringPatterns.Patterns/PromptEngineering/PromptDemos.cs)
- [ChatContracts.cs](../../src/AIEngineeringPatterns.Core/Runtime/ChatContracts.cs)
- [DeterministicMockProvider.cs](../../src/AIEngineeringPatterns.Patterns/LlmIntegration/DeterministicMockProvider.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Context Injection** under **Prompt Engineering** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run context-injection --json
```

Use `docs context-injection` in the same CLI to read the packaged guide.

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "The next status review is Tuesday at 14:00 UTC.",
  "steps": [
    {
      "stage": "injected-context",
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

Context adds relevant evidence. Every added field consumes space and may become stale.

## Security Considerations

Select only permitted fields and keep control instructions in the System role.

## Performance Considerations

Serialization and extra context increase input size for the same single request.

## Common Mistakes

Treating a JSON wrapper as a trust boundary confuses serialization with authorization.

## When to Use

A few known structured attributes can answer the question.

## When Not to Use

The relevant data must first be discovered across a collection with retrieval and access checks.
