# Metadata Filtering

**Available** · `metadata-filtering`

## Problem Statement

A relevant-looking document can be outside the caller's workspace or topic filter.

## Technical Background

The retrieval scope establishes who can read each document before metadata filtering and scoring.

## Pattern Overview

Search the authorized synthetic corpus and inspect the resulting evidence. The default grounded answer uses the deterministic chat fixture.

## Architecture Diagram

```mermaid
flowchart LR
    A["RagDemos"] --> B["DocumentIngestion"] --> C["RagCorpus scoped documents"] --> D["RagPipeline"]
```

## Implementation Walkthrough

Search equipment documents for stock. Inspect admitted documents and the excluded bulletin across both indexes.

## Relevant Source Files

- [RagDemos.cs](../../src/AIEngineeringPatterns.Patterns/Retrieval/RagDemos.cs)
- [RagCorpus.cs](../../src/AIEngineeringPatterns.Patterns/Retrieval/RagCorpus.cs)
- [RagPipeline.cs](../../src/AIEngineeringPatterns.Patterns/Retrieval/RagPipeline.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Metadata Filtering** under **Retrieval-Augmented Generation** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run metadata-filtering --json
```

Use `docs metadata-filtering` in the same CLI to read the packaged guide.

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
      "indexedDocuments": [
        "harbor-card",
        "harbor-dispatch",
        "harbor-stock",
        "trail-dispatch",
        "trail-stock"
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

Filtering protects scope and improves relevance. A restrictive predicate can reduce recall.

## Security Considerations

Apply owner and reader access before the topic filter and before any data enters search scoring.

## Performance Considerations

A smaller admitted set reduces scoring work in the fixture.

## Common Mistakes

Filtering the retrieved output after indexing can preserve access-dependent scores or reveal hidden metadata.

## When to Use

Documents have known owners, reader scopes and searchable topics.

## When Not to Use

The corpus is one public scope and no useful metadata predicates exist.
