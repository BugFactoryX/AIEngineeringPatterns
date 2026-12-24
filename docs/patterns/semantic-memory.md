# Semantic Memory

**Available** · `semantic-memory`

## Problem Statement

An older observation can use different terms from the current question.

## Technical Background

The scoped memory archive uses ETAP 6 deterministic concept embeddings and cosine retrieval.

## Pattern Overview

The offline conversation fixture assembles a scoped active prompt and records completed turns in the selected store.

## Architecture Diagram

```mermaid
flowchart LR
    A["MemoryDemos"] --> X["MemoryDialogue"] --> B["MemoryContextBuilder"] --> C["MemoryRetrieval"] --> D["InMemoryVectorStore"]
```

## Implementation Walkthrough

Search Quay supply in the active session and inspect score and source turn for the earlier stock fact.

## Relevant Source Files

- [MemoryDemos.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/MemoryDemos.cs)
- [MemoryDialogue.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/MemoryDialogue.cs)
- [InMemoryVectorStore.cs](../../src/AIEngineeringPatterns.Patterns/Retrieval/InMemoryVectorStore.cs)
- [MemoryRetrieval.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/MemoryRetrieval.cs)
- [MemoryChat.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/MemoryChat.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Semantic Memory** under **Context and Memory** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run semantic-memory --json
```

Use `docs semantic-memory` in the same CLI to read the packaged guide.

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "Harbor kit stock is 12 units (turn 3).",
  "value": {
    "storage": "inMemory",
    "completedTurns": 7,
    "modelTurns": [
      {
        "turnId": "remember-repair"
      },
      {
        "turnId": "recall-harbor",
        "retrieval": "semantic",
        "matches": [
          {
            "entry": {
              "turn": 3,
              "fact": {
                "key": {
                  "subject": "harborKit",
                  "field": "stockUnits"
                },
                "value": 12
              }
            },
            "score": 0.9999999999999998
          }
        ]
      }
    ]
  }
}
```

## Testing

The memory runtime and store suites check budget, order, retention and scope. Process-level tests check separate invocations of the SQLite lesson.

```sh
dotnet test AIEngineeringPatterns.slnx -c Release --no-build --filter "FullyQualifiedName~MemoryRuntimeTests|FullyQualifiedName~MemoryStoreTests"
```

[MemoryRuntimeTests.cs](../../tests/AIEngineeringPatterns.Tests/ContextAndMemory/MemoryRuntimeTests.cs) · [MemoryStoreTests.cs](../../tests/AIEngineeringPatterns.Tests/ContextAndMemory/Storage/MemoryStoreTests.cs)

## Advantages and Disadvantages

Concept matches help compare the retrieval mechanism. The fixed synthetic vocabulary limits coverage.

## Security Considerations

Filter owner and session before vector retrieval and use only typed candidates in active context.

## Performance Considerations

Embedding and ranking cost grows with archive size. The demonstration uses a small bounded archive.

## Common Mistakes

Interpreting fixture scores as external model quality or mixing scopes invalidates the conclusion.

## When to Use

A recent window can miss older facts phrased with known synonyms.

## When Not to Use

The target fact has an exact key lookup that is already preferable.
