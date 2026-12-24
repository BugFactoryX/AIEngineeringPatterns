# Context Assembly

**Available** · `context-assembly`

## Problem Statement

Sending raw chunks can exceed the prompt budget or pass unnecessary text to the model.

## Technical Background

RagGrounding projects typed facts and source IDs under byte and conservative token limits.

## Pattern Overview

Search the authorized synthetic corpus and inspect the resulting evidence. The default grounded answer uses the deterministic chat fixture.

## Architecture Diagram

```mermaid
flowchart LR
    A["RagDemos"] --> B["RagPipeline"] --> C["RagGrounding.Assemble"]
```

## Implementation Walkthrough

Inspect exactly which complete facts enter the context. The pipeline can abstain if no complete fact fits.

## Relevant Source Files

- [RagDemos.cs](../../src/AIEngineeringPatterns.Patterns/Retrieval/RagDemos.cs)
- [RagGrounding.cs](../../src/AIEngineeringPatterns.Patterns/Retrieval/RagGrounding.cs)
- [RagPipeline.cs](../../src/AIEngineeringPatterns.Patterns/Retrieval/RagPipeline.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Context Assembly** under **Retrieval-Augmented Generation** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run context-assembly --json
```

Inspect `value.context` for the submitted projection and the estimated input.

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "Harbor kit stock is 12 units [harbor-stock:1].",
  "value": {
    "answer": {
      "status": "accepted",
      "citation": {
        "id": "harbor-stock:1",
        "factLine": 4
      },
      "value": 12
    },
    "context": {
      "eligibleFacts": 2,
      "contextUtf8Bytes": 95,
      "estimatedInputTokens": 341,
      "modelInput": {
        "subject": "harborKit",
        "field": "stockUnits",
        "facts": [
          {
            "citation": "harbor-stock:1",
            "value": 12
          }
        ]
      }
    }
  }
}
```

## Testing

The retrieval runtime tests check end-to-end fixture outcomes. The linked component suite checks the local retrieval or grounding rules used here.

```sh
dotnet test AIEngineeringPatterns.slnx -c Release --no-build --filter "FullyQualifiedName~RagRuntimeTests|FullyQualifiedName~GroundingTests"
```

[RagRuntimeTests.cs](../../tests/AIEngineeringPatterns.Tests/Retrieval/RagRuntimeTests.cs) · [GroundingTests.cs](../../tests/AIEngineeringPatterns.Tests/Retrieval/GroundingTests.cs)

## Advantages and Disadvantages

A bounded projection keeps citations meaningful. It can omit otherwise relevant evidence under a tight budget.

## Security Considerations

Submit data in its own role under application-owned instructions. Keep raw document text outside the model payload.

## Performance Considerations

Count UTF-8 bytes and estimated input together and reserve space for response handling.

## Common Mistakes

Truncating serialized evidence mid-record can break its citation and parsing contract.

## When to Use

A model needs selected facts with a traceable bounded context.

## When Not to Use

The application must analyze entire documents and has a separately designed model workflow for that task.
