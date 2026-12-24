# Vector Search

**Available** · `vector-search`

## Problem Statement

A retrieval pipeline needs a reproducible way to compare embedded query and document vectors.

## Technical Background

The in-memory vector store scores positive cosine similarities and uses stable IDs to break ties.

## Pattern Overview

Search the authorized synthetic corpus and inspect the resulting evidence. The default grounded answer uses the deterministic chat fixture.

## Architecture Diagram

```mermaid
flowchart LR
    A["RagDemos"] --> B["RagPipeline"] --> C["InMemoryVectorStore"]
```

## Implementation Walkthrough

Search for Trail stock. Compare candidate vectors and their cosine scores for eligible chunks.

## Relevant Source Files

- [RagDemos.cs](../../src/AIEngineeringPatterns.Patterns/Retrieval/RagDemos.cs)
- [InMemoryVectorStore.cs](../../src/AIEngineeringPatterns.Patterns/Retrieval/InMemoryVectorStore.cs)
- [RagPipeline.cs](../../src/AIEngineeringPatterns.Patterns/Retrieval/RagPipeline.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Vector Search** under **Retrieval-Augmented Generation** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run vector-search --json
```

Use `docs vector-search` in the same CLI to read the packaged guide.

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "Trail kit stock is 5 units [trail-stock:1].",
  "value": {
    "answer": {
      "status": "accepted",
      "citation": {
        "id": "trail-stock:1",
        "factLine": 4
      },
      "value": 5
    },
    "retrieval": {
      "matches": [
        {
          "chunkId": "trail-stock:1",
          "similarity": 0.9999999999999998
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

Cosine search is simple and repeatable on this fixture. A linear scan grows with collection size.

## Security Considerations

Build the search view over authorized, metadata-matching chunks.

## Performance Considerations

A bounded in-memory index helps inspection. The lesson does not measure large-index latency.

## Common Mistakes

Mixing query vectors and document vectors from different embedding revisions invalidates similarity.

## When to Use

Compare short vectors under a shared embedding contract.

## When Not to Use

The application needs a persistent service with indexing and latency guarantees at scale.
