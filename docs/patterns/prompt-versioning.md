# Prompt Versioning

**Available** · `prompt-versioning`

## Problem Statement

A prompt edit can change routing behavior with no source-code changes in the caller.

## Technical Background

The packaged routing revisions have explicit identifiers. The runtime fingerprints ordered messages and response format.

## Pattern Overview

Run the synthetic support ticket through the selected input layout. The deterministic provider matches the bounded lesson input and the runtime reports its result.

## Architecture Diagram

```mermaid
flowchart LR
    A["PromptDemos"] --> B["ChatMessage sequence"] --> C["PatternExecutionEngine"] --> D["IChatProvider"]
```

## Implementation Walkthrough

Run the second packaged routing prompt on a reset-link ticket. Compare the revision and fingerprint with the two runs in Prompt Optimization.

## Relevant Source Files

- [route-ticket-v2.md](../../src/AIEngineeringPatterns.Patterns/PromptEngineering/Prompts/route-ticket-v2.md)
- [PromptDemos.cs](../../src/AIEngineeringPatterns.Patterns/PromptEngineering/PromptDemos.cs)
- [ChatContracts.cs](../../src/AIEngineeringPatterns.Core/Runtime/ChatContracts.cs)
- [DeterministicMockProvider.cs](../../src/AIEngineeringPatterns.Patterns/LlmIntegration/DeterministicMockProvider.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Prompt Versioning** under **Prompt Engineering** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run prompt-versioning --json
```

Use `docs prompt-versioning` in the same CLI to read the packaged guide.

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "technical",
  "steps": [
    {
      "stage": "versioned-prompt",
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

Revision and fingerprint improve traceability. A version still needs tests and a clear rollout decision.

## Security Considerations

A fingerprint helps identify input and format changes. Access controls still apply to actual prompt content.

## Performance Considerations

The bounded hash is cheaper than dispatch. Record the revision before making the request.

## Common Mistakes

Treating identical revision names as proof that the rendered messages were identical obscures input drift.

## When to Use

Trace a prompt change across tests and executions.

## When Not to Use

A string is only terminal presentation and never crosses the model boundary.
