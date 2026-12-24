# Reranking

**Available** · `reranking`

## Problem Statement

The highest first-pass result can be a bulletin rather than the fact needed to answer the question.

## Technical Background

The deterministic second pass prefers a typed fact matching the requested subject and field.

## Pattern Overview

Search the authorized synthetic corpus and inspect the resulting evidence. The default grounded answer uses the deterministic chat fixture.

## Architecture Diagram

```mermaid
flowchart LR
    A["RagDemos"] --> B["RagPipeline"] --> C["RagPipeline reranking"]
```

## Implementation Walkthrough

Compare the Harbor bulletin's first position with the validated stock fact's later first position after reranking.

## Relevant Source Files

- [RagDemos.cs](../../src/AIEngineeringPatterns.Patterns/Retrieval/RagDemos.cs)
- [RagPipeline.cs](../../src/AIEngineeringPatterns.Patterns/Retrieval/RagPipeline.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Reranking** under **Retrieval-Augmented Generation** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run reranking --json
```

Use `docs reranking` in the same CLI to read the packaged guide.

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
    "retrieval": {
      "beforeRerank": [
        {
          "chunkId": "harbor-bulletin:1"
        }
      ],
      "afterRerank": [
        {
          "chunkId": "harbor-stock:1"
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

A task-specific second pass improves focus. It cannot recover candidates omitted by the first pass.

## Security Considerations

Only rerank candidates already admitted by the same access scope.

## Performance Considerations

The reranker works on an existing bounded candidate set and preserves base scores.

## Common Mistakes

Discarding the first-pass order hides the reason for the final rank change.

## When to Use

Candidate recall is adequate and typed relevance can distinguish the best evidence.

## When Not to Use

First-pass evidence is missing or the application has no agreed reranking rule.
