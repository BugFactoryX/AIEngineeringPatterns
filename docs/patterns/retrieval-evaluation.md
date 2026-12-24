# Retrieval Evaluation

**Available** · `retrieval-evaluation`

## Problem Statement

Search changes need measured evidence beyond one plausible example answer.

## Technical Background

RagEvaluation compares actual rankings with fixed relevance labels and checks scoped filtering and citation gates.

## Pattern Overview

Search the authorized synthetic corpus and inspect the resulting evidence. The default grounded answer uses the deterministic chat fixture.

## Architecture Diagram

```mermaid
flowchart LR
    A["RagDemos"] --> B["RagEvaluation"] --> C["RagPipeline"] --> D["Fixture metrics"]
```

## Implementation Walkthrough

Inspect Precision, Recall, Precision@3, Recall@3 and Mean Reciprocal Rank, then compare the three named profiles in the result.

## Relevant Source Files

- [RagDemos.cs](../../src/AIEngineeringPatterns.Patterns/Retrieval/RagDemos.cs)
- [RagEvaluation.cs](../../src/AIEngineeringPatterns.Patterns/Retrieval/RagEvaluation.cs)
- [RagPipeline.cs](../../src/AIEngineeringPatterns.Patterns/Retrieval/RagPipeline.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Retrieval Evaluation** under **Retrieval-Augmented Generation** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run retrieval-evaluation --json
```

Use `docs retrieval-evaluation` in the same CLI to read the packaged guide.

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
    "evaluation": {
      "k": 3,
      "retrieval": [
        {
          "mode": "keyword",
          "precisionAtK": 0.23809523809523808,
          "recallAtK": 0.7,
          "meanReciprocalRank": 0.5666666666666667
        },
        {
          "mode": "vector",
          "precisionAtK": 0.2857142857142857,
          "recallAtK": 0.9,
          "meanReciprocalRank": 0.9
        },
        {
          "mode": "hybrid",
          "precisionAtK": 0.2857142857142857,
          "recallAtK": 0.9,
          "meanReciprocalRank": 0.9
        }
      ],
      "citationCorrectness": 1
    }
  }
}
```

## Testing

The retrieval runtime tests check end-to-end fixture outcomes. The linked component suite checks the local retrieval or grounding rules used here.

```sh
dotnet test AIEngineeringPatterns.slnx -c Release --no-build --filter "FullyQualifiedName~RagRuntimeTests|FullyQualifiedName~RetrievalEvaluationTests"
```

[RagRuntimeTests.cs](../../tests/AIEngineeringPatterns.Tests/Retrieval/RagRuntimeTests.cs) · [RetrievalEvaluationTests.cs](../../tests/AIEngineeringPatterns.Tests/Retrieval/RetrievalEvaluationTests.cs)

## Advantages and Disadvantages

Deterministic judgments make regressions visible. The small synthetic corpus cannot predict production quality.

## Security Considerations

Use authorized synthetic cases and include empty, untrusted or inaccessible evidence scenarios.

## Performance Considerations

Evaluation repeats retrieval across profiles. Fixed labels and bounded rankings keep test runs reproducible.

## Common Mistakes

Claiming quality from a result with an undefined denominator hides the missing evidence.

## When to Use

Compare retrieval implementations or policy changes under an agreed fixture.

## When Not to Use

Production model quality requires representative approved data and a separate evaluation design.
