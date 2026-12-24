# Embedding Generation

**Available** · `embedding-generation`

## Problem Statement

The retrieval stack needs known vector behavior during offline development.

## Technical Background

The embedding provider emits deterministic dimensions for a fixed vocabulary and publishes its revision.

## Pattern Overview

Search the authorized synthetic corpus and inspect the resulting evidence. The default grounded answer uses the deterministic chat fixture.

## Architecture Diagram

```mermaid
flowchart LR
    A["RagDemos"] --> B["RagPipeline"] --> C["DeterministicEmbeddingProvider"]
```

## Implementation Walkthrough

Inspect the query embedding, a returned chunk vector where available, and the fixture revision.

## Relevant Source Files

- [RagDemos.cs](../../src/AIEngineeringPatterns.Patterns/Retrieval/RagDemos.cs)
- [Embeddings.cs](../../src/AIEngineeringPatterns.Patterns/Retrieval/Embeddings.cs)
- [RagPipeline.cs](../../src/AIEngineeringPatterns.Patterns/Retrieval/RagPipeline.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Embedding Generation** under **Retrieval-Augmented Generation** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run embedding-generation --json
```

Use `docs embedding-generation` in the same CLI to read the packaged guide.

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "Harbor kit storage is 18 °C [harbor-stock:3].",
  "value": {
    "answer": {
      "status": "accepted",
      "citation": {
        "id": "harbor-stock:3",
        "factLine": 10
      },
      "value": 18
    },
    "embeddingRevision": "synthetic-concepts-v1",
    "queryEmbedding": [
      1,
      0,
      0,
      0,
      0,
      1,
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

Stable vectors make contract changes observable. Limited fixture vocabulary constrains meaning.

## Security Considerations

Keep user and document data scoped before embedding. This lesson performs no external embedding requests.

## Performance Considerations

Vector construction is cheap for the fixture. The timings say nothing about hosted inference.

## Common Mistakes

Using fixture scores to claim general semantic quality misrepresents the evidence.

## When to Use

A local integration or test needs stable vectors and revisions.

## When Not to Use

A deployment requires embedding quality for unseen language and must establish it independently.
