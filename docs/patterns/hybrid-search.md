# Hybrid Search

**Available** · `hybrid-search`

## Problem Statement

One query can benefit from both exact words and concept-level relevance.

## Technical Background

RagPipeline combines BM25 and cosine candidate ranks using reciprocal rank fusion with a constant of 60.

## Pattern Overview

Search the authorized synthetic corpus and inspect the resulting evidence. The default grounded answer uses the deterministic chat fixture.

## Architecture Diagram

```mermaid
flowchart LR
    A["RagDemos"] --> B["RagPipeline"] --> C["RagPipeline rank fusion"]
```

## Implementation Walkthrough

Compare the two channel scores for Harbor dispatch, then inspect the fused and reranked orders.

## Relevant Source Files

- [RagDemos.cs](../../src/AIEngineeringPatterns.Patterns/Retrieval/RagDemos.cs)
- [RagPipeline.cs](../../src/AIEngineeringPatterns.Patterns/Retrieval/RagPipeline.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Hybrid Search** under **Retrieval-Augmented Generation** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run hybrid-search --json
```

Use `docs hybrid-search` in the same CLI to read the packaged guide.

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "Harbor kit dispatch takes 2 days [harbor-dispatch:1].",
  "value": {
    "answer": {
      "status": "accepted",
      "citation": {
        "id": "harbor-dispatch:1",
        "factLine": 4
      },
      "value": 2
    },
    "retrieval": {
      "matches": [
        {
          "chunkId": "harbor-dispatch:1",
          "fusionScore": 0.03278688524590164
        }
      ]
    }
  }
}
```

## Testing

The retrieval runtime tests check end-to-end fixture outcomes. The linked component suite checks the local retrieval or grounding rules used here.

```sh
dotnet test AIEngineeringPatterns.slnx -c Release --no-build --filter "FullyQualifiedName~RagRuntimeTests|FullyQualifiedName~RetrievalTests"
```

[RagRuntimeTests.cs](../../tests/AIEngineeringPatterns.Tests/Retrieval/RagRuntimeTests.cs) · [RetrievalTests.cs](../../tests/AIEngineeringPatterns.Tests/Retrieval/RetrievalTests.cs)

## Advantages and Disadvantages

Rank fusion avoids assuming comparable score scales. It adds a retrieval channel and tuning choices.

## Security Considerations

Use the same access-filtered corpus for both channels and retain source provenance.

## Performance Considerations

The fixture computes both channels for every profile to expose comparable scores. Hybrid ranking combines their rank positions before reranking.

## Common Mistakes

Adding raw BM25 and cosine values directly can let one score scale dominate.

## When to Use

Exact terms and related concepts both supply useful candidates.

## When Not to Use

One channel meets measured needs and the extra computation is unjustified.
