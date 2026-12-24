# Prompt Optimization

**Available** · `prompt-optimization`

## Problem Statement

A prompt revision needs evidence tied to the same input and expected answer.

## Technical Background

Pairwise fixture evaluation compares two revisions on one fixed oracle label.

## Pattern Overview

Run the synthetic support ticket through the selected input layout. The deterministic provider matches the bounded lesson input and the runtime reports its result.

## Architecture Diagram

```mermaid
flowchart LR
    A["PromptDemos"] --> B["PatternWorkflow"] --> C["PatternExecutionEngine"] --> D["IChatProvider"]
```

## Implementation Walkthrough

Run the baseline and candidate prompts against the same ticket. Read both match flags and the prompt revision in each recorded step.

## Relevant Source Files

- [route-ticket-v1.md](../../src/AIEngineeringPatterns.Patterns/PromptEngineering/Prompts/route-ticket-v1.md)
- [route-ticket-v2.md](../../src/AIEngineeringPatterns.Patterns/PromptEngineering/Prompts/route-ticket-v2.md)
- [PromptDemos.cs](../../src/AIEngineeringPatterns.Patterns/PromptEngineering/PromptDemos.cs)
- [PatternWorkflow.cs](../../src/AIEngineeringPatterns.Core/Runtime/PatternWorkflow.cs)
- [DeterministicMockProvider.cs](../../src/AIEngineeringPatterns.Patterns/LlmIntegration/DeterministicMockProvider.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Prompt Optimization** under **Prompt Engineering** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run prompt-optimization --json
```

Use `docs prompt-optimization` in the same CLI to read the packaged guide.

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "delivery",
  "value": {
    "expected": "delivery",
    "baselineMatched": false,
    "candidateMatched": true
  }
}
```

## Testing

The prompt tests inspect the message and revision evidence. The runtime tests exercise shared request and budget limits.

```sh
dotnet test AIEngineeringPatterns.slnx -c Release --no-build --filter "FullyQualifiedName~PromptPatternTests|FullyQualifiedName~ExecutionEngineTests"
```

[PromptPatternTests.cs](../../tests/AIEngineeringPatterns.Tests/PromptEngineering/PromptPatternTests.cs) · [ExecutionEngineTests.cs](../../tests/AIEngineeringPatterns.Tests/Runtime/ExecutionEngineTests.cs)

## Advantages and Disadvantages

Fixed inputs make regressions reproducible. One example provides very narrow coverage.

## Security Considerations

Keep evaluation inputs synthetic and score with an application-owned expected result.

## Performance Considerations

A successful comparison runs one request per revision. Qualify runtime costs separately from the fixture.

## Common Mistakes

Using one fixture match as a benchmark of model quality overstates the result.

## When to Use

Verify that your comparison process can distinguish two revisions against a fixed case.

## When Not to Use

A release requires population-level live model evidence or an agreed statistical benchmark.
