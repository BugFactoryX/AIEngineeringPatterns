# Basic RAG

**Available** · `basic-rag`

## Problem Statement

A model cannot answer a current inventory question from the prompt alone.

## Technical Background

Retrieval supplies a bounded, typed context and the application verifies the returned citation against the supplied facts.

## Pattern Overview

Search the authorized synthetic corpus and inspect the resulting evidence. The default grounded answer uses the deterministic chat fixture.

## Architecture Diagram

```mermaid
flowchart LR
    A["RagDemos"] --> B["RagPipeline"] --> C["RagGrounding"]
```

## Implementation Walkthrough

Parse the packaged corpus, search authorized chunks, select a stock fact, and submit one buffered request for the Harbor stock answer.

## Relevant Source Files

- [RagDemos.cs](../../src/AIEngineeringPatterns.Patterns/Retrieval/RagDemos.cs)
- [RagGrounding.cs](../../src/AIEngineeringPatterns.Patterns/Retrieval/RagGrounding.cs)
- [RagPipeline.cs](../../src/AIEngineeringPatterns.Patterns/Retrieval/RagPipeline.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Basic RAG** under **Retrieval-Augmented Generation** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run basic-rag --json
```

Use `docs basic-rag` in the same CLI to read the packaged guide.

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

Search gives the model evidence. The result can remain unanswered when the evidence is missing.

## Security Considerations

The application grants document access before scoring and accepts citations only to submitted evidence.

## Performance Considerations

Ingestion and retrieval precede the fixture request. Inspect separate stage timing and token estimates.

## Common Mistakes

Using a high search rank as proof that a document supports the answer skips validation.

## When to Use

Answers must be grounded in a known authorized corpus.

## When Not to Use

A direct deterministic lookup can already answer every supported question.
