# Semantic Search

**Available** · `semantic-search`

## Problem Statement

A question can use different words for concepts expressed in the corpus.

## Technical Background

The deterministic concept embedding maps configured synonyms into shared vector dimensions.

## Pattern Overview

Search the authorized synthetic corpus and inspect the resulting evidence. The default grounded answer uses the deterministic chat fixture.

## Architecture Diagram

```mermaid
flowchart LR
    A["RagDemos"] --> B["RagPipeline"] --> C["DeterministicEmbeddingProvider"]
```

## Implementation Walkthrough

Search for Quay supply. Inspect the positive cosine score for material with no exact query terms.

## Relevant Source Files

- [RagDemos.cs](../../src/AIEngineeringPatterns.Patterns/Retrieval/RagDemos.cs)
- [Embeddings.cs](../../src/AIEngineeringPatterns.Patterns/Retrieval/Embeddings.cs)
- [RagPipeline.cs](../../src/AIEngineeringPatterns.Patterns/Retrieval/RagPipeline.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Semantic Search** under **Retrieval-Augmented Generation** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run semantic-search --json
```

Use `docs semantic-search` in the same CLI to read the packaged guide.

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
    "embeddingRevision": "synthetic-concepts-v1",
    "queryEmbedding": [
      1,
      0,
      0,
      1,
      0,
      0,
      0,
      0
    ]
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

Configured concepts resolve known vocabulary differences. The tiny fixed vocabulary cannot establish general semantic quality.

## Security Considerations

Embed only accessible documents and treat the query and its retrieved content as data.

## Performance Considerations

This small fixture performs in-memory cosine comparison after the embedding calculation.

## Common Mistakes

Reporting these results as quality evidence for an external embedding model overstates the demonstration.

## When to Use

Verify the retrieval path when equivalent concepts lack exact words.

## When Not to Use

The task requires open-domain language behavior or validated external embedding quality.
