# Query Expansion

**Available** · `query-expansion`

## Problem Statement

A user phrase may omit vocabulary used by a relevant document.

## Technical Background

Query expansion retains the original terms and adds configured related terms.

## Pattern Overview

Search the authorized synthetic corpus and inspect the resulting evidence. The default grounded answer uses the deterministic chat fixture.

## Architecture Diagram

```mermaid
flowchart LR
    A["RagDemos"] --> B["RagPipeline"] --> C["RagQuery"]
```

## Implementation Walkthrough

Search Ridge shipping and inspect trail and dispatch in the processed query and resulting ranks.

## Relevant Source Files

- [RagDemos.cs](../../src/AIEngineeringPatterns.Patterns/Retrieval/RagDemos.cs)
- [RagQuery.cs](../../src/AIEngineeringPatterns.Patterns/Retrieval/RagQuery.cs)
- [RagPipeline.cs](../../src/AIEngineeringPatterns.Patterns/Retrieval/RagPipeline.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Query Expansion** under **Retrieval-Augmented Generation** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run query-expansion --json
```

Use `docs query-expansion` in the same CLI to read the packaged guide.

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "Trail kit dispatch takes 4 days [trail-dispatch:1].",
  "value": {
    "answer": {
      "status": "accepted",
      "citation": {
        "id": "trail-dispatch:1",
        "factLine": 4
      },
      "value": 4
    },
    "query": {
      "original": "Ridge shipping",
      "normalized": "ridge shipping",
      "rewritten": "ridge shipping",
      "addedTerms": [
        "trail",
        "dispatch"
      ],
      "searchTerms": [
        "ridge",
        "shipping",
        "trail",
        "dispatch"
      ],
      "subject": "trailKit",
      "field": "dispatchDays"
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

Expansion can improve recall. Loose aliases can add irrelevant candidates.

## Security Considerations

Use application-controlled expansion entries and preserve the original question for review.

## Performance Considerations

Extra terms increase candidate scoring work. The local table introduces no additional model request.

## Common Mistakes

Replacing the original terms loses the evidence needed to compare expansion with the base query.

## When to Use

A few reliable aliases complement useful original keywords.

## When Not to Use

Query precision is already high and broader related terms mostly add noise.
