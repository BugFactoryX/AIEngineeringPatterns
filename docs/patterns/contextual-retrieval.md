# Contextual Retrieval

**Available** · `contextual-retrieval`

## Problem Statement

A chunk can omit the subject that appears in its document title or heading.

## Technical Background

The contextual indexing profile includes selected title, heading and registered subject text alongside the chunk body.

## Pattern Overview

Search the authorized synthetic corpus and inspect the resulting evidence. The default grounded answer uses the deterministic chat fixture.

## Architecture Diagram

```mermaid
flowchart LR
    A["RagDemos"] --> B["RagPipeline"] --> C["RagPipeline contextual index"]
```

## Implementation Walkthrough

Compare Trail dispatch under body-only and contextual profiles and inspect the resulting candidate change.

## Relevant Source Files

- [RagDemos.cs](../../src/AIEngineeringPatterns.Patterns/Retrieval/RagDemos.cs)
- [RagPipeline.cs](../../src/AIEngineeringPatterns.Patterns/Retrieval/RagPipeline.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Contextual Retrieval** under **Retrieval-Augmented Generation** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run contextual-retrieval --json
```

Use `docs contextual-retrieval` in the same CLI to read the packaged guide.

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
    "retrieval": {
      "bodyOnlyOrder": [
        {
          "chunkId": "trail-stock:1"
        }
      ],
      "afterRerank": [
        {
          "chunkId": "trail-dispatch:1"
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

Index context can recover implicit subject references. Generic repeated labels can make rankings less discriminating.

## Security Considerations

Use trusted scoped metadata and preserve the original source identity for citation.

## Performance Considerations

Additional index terms or vector inputs cost space and work. Both variants remain inspectable offline.

## Common Mistakes

Citing injected index metadata as if it were the original supporting line can misstate the source.

## When to Use

Short chunks rely on trusted document context for retrieval.

## When Not to Use

Each indexed record already carries its own complete subject and field.
