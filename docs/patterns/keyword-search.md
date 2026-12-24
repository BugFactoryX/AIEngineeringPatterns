# Keyword Search

**Available** · `keyword-search`

## Problem Statement

Rare exact terms and term frequency should affect lexical ranking.

## Technical Background

KeywordSearch uses BM25 statistics over the same filtered collection it searches.

## Pattern Overview

Search the authorized synthetic corpus and inspect the resulting evidence. The default grounded answer uses the deterministic chat fixture.

## Architecture Diagram

```mermaid
flowchart LR
    A["RagDemos"] --> B["RagPipeline"] --> C["KeywordSearch"]
```

## Implementation Walkthrough

Search for Harbor storage degrees and inspect lexical scores on the returned chunks.

## Relevant Source Files

- [RagDemos.cs](../../src/AIEngineeringPatterns.Patterns/Retrieval/RagDemos.cs)
- [KeywordSearch.cs](../../src/AIEngineeringPatterns.Patterns/Retrieval/KeywordSearch.cs)
- [RagPipeline.cs](../../src/AIEngineeringPatterns.Patterns/Retrieval/RagPipeline.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Keyword Search** under **Retrieval-Augmented Generation** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run keyword-search --json
```

Use `docs keyword-search` in the same CLI to read the packaged guide.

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
    "retrieval": {
      "matches": [
        {
          "chunkId": "harbor-stock:3",
          "keywordScore": 5.013768393473149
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

BM25 offers understandable matches for exact terms. Unrecognized synonyms can be missed.

## Security Considerations

Calculate corpus statistics after access and topic filtering to avoid using out-of-scope documents.

## Performance Considerations

Term statistics and candidate scoring use the small authorized collection in memory.

## Common Mistakes

Folding inaccessible text into document frequencies changes scores across access scopes.

## When to Use

Domain terms and identifiers carry meaning reliably.

## When Not to Use

Paraphrases without common keywords dominate and no lexical signal is available.
