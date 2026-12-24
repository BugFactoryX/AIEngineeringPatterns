# Citation Grounding

**Available** · `citation-grounding`

## Problem Statement

A model can refer to an invented citation or attach an existing ID to the wrong value.

## Technical Background

The host validates the returned fact and citation ID against the same set of trusted projections submitted to the model.

## Pattern Overview

Search the authorized synthetic corpus and inspect the resulting evidence. The default grounded answer uses the deterministic chat fixture.

## Architecture Diagram

```mermaid
flowchart LR
    A["RagDemos"] --> B["RagGrounding.Assemble"] --> C["IChatProvider response"] --> D["RagGrounding.Validate"]
```

## Implementation Walkthrough

Ask about Trail warranty and tie the accepted citation back to its original source line.

## Relevant Source Files

- [RagDemos.cs](../../src/AIEngineeringPatterns.Patterns/Retrieval/RagDemos.cs)
- [RagGrounding.cs](../../src/AIEngineeringPatterns.Patterns/Retrieval/RagGrounding.cs)
- [RagPipeline.cs](../../src/AIEngineeringPatterns.Patterns/Retrieval/RagPipeline.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Citation Grounding** under **Retrieval-Augmented Generation** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run citation-grounding --json
```

Append `--show-sources` to verify the fact against the original source line.

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "Trail kit warranty lasts 18 months [trail-stock:2].",
  "value": {
    "answer": {
      "status": "accepted",
      "citation": {
        "id": "trail-stock:2",
        "factLine": 8
      },
      "value": 18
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

Local validation checks the exact evidence relationship. It applies to the bounded facts the application can represent.

## Security Considerations

Reject unknown and mismatched IDs and avoid rendering them as accepted citations.

## Performance Considerations

A local lookup and typed value comparison follow the model request.

## Common Mistakes

Checking that a citation ID exists somewhere in the corpus can accept the wrong supporting fact.

## When to Use

Answers require traceable support from the exact selected context.

## When Not to Use

The desired response is creative prose with no evidence contract.
