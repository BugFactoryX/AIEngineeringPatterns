# Query Rewriting

**Available** · `query-rewriting`

## Problem Statement

An abbreviated query can miss terms actually used in the corpus.

## Technical Background

RagQuery uses a visible deterministic rewrite table for whole terms.

## Pattern Overview

Search the authorized synthetic corpus and inspect the resulting evidence. The default grounded answer uses the deterministic chat fixture.

## Architecture Diagram

```mermaid
flowchart LR
    A["RagDemos"] --> B["RagPipeline"] --> C["RagQuery"]
```

## Implementation Walkthrough

Inspect the normalized terms wkshp hrs and the rewritten terms repair opening before lexical retrieval.

## Relevant Source Files

- [RagDemos.cs](../../src/AIEngineeringPatterns.Patterns/Retrieval/RagDemos.cs)
- [RagQuery.cs](../../src/AIEngineeringPatterns.Patterns/Retrieval/RagQuery.cs)
- [RagPipeline.cs](../../src/AIEngineeringPatterns.Patterns/Retrieval/RagPipeline.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Query Rewriting** under **Retrieval-Augmented Generation** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run query-rewriting --json
```

Use `docs query-rewriting` in the same CLI to read the packaged guide.

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "Repair desk opens at 09:00 [repair-desk:1].",
  "value": {
    "answer": {
      "status": "accepted",
      "citation": {
        "id": "repair-desk:1",
        "factLine": 4
      },
      "value": 9
    },
    "query": {
      "original": "wkshp hrs",
      "normalized": "wkshp hrs",
      "rewritten": "repair opening",
      "addedTerms": [],
      "searchTerms": [
        "repair",
        "opening"
      ],
      "subject": "repairDesk",
      "field": "openingHour"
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

Deterministic rewrites are explainable and testable. Unseen abbreviations pass through unchanged.

## Security Considerations

Treat rewritten terms as query data. Rewriting grants no additional document access.

## Performance Considerations

A short local transformation runs before the search and adds no model call.

## Common Mistakes

Replacing substrings rather than whole terms can change unrelated words.

## When to Use

A small verified alias table covers recurring abbreviations.

## When Not to Use

User meaning is ambiguous enough that a fixed rewrite risks changing the intent.
