# Memory Retrieval

**Available** · `memory-retrieval`

## Problem Statement

Useful older facts can be omitted from the recent model context.

## Technical Background

MemoryRetrieval applies the ETAP 6 keyword ranker to the active scoped archive.

## Pattern Overview

The offline conversation fixture assembles a scoped active prompt and records completed turns in the selected store.

## Architecture Diagram

```mermaid
flowchart LR
    A["MemoryDemos"] --> X["MemoryDialogue"] --> B["MemoryContextBuilder"] --> C["MemoryRetrieval"] --> D["KeywordSearch"]
```

## Implementation Walkthrough

Use exact question terms to find an older stock observation. Compare the scored result with the short-term window.

## Relevant Source Files

- [MemoryDemos.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/MemoryDemos.cs)
- [MemoryDialogue.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/MemoryDialogue.cs)
- [MemoryRetrieval.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/MemoryRetrieval.cs)
- [MemoryChat.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/MemoryChat.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Memory Retrieval** under **Context and Memory** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run memory-retrieval --json
```

Use `docs memory-retrieval` in the same CLI to read the packaged guide.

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
        "retrieval": "keyword",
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
            "score": 2.801152469096897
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

Retrieval can recover relevant old facts. BM25 depends on lexical overlap.

## Security Considerations

Keep the archive session-scoped and mark retrieved content as data.

## Performance Considerations

Search adds local work before the model call and supplies only bounded matches.

## Common Mistakes

Including the entire historical archive as a fallback defeats the budget and access boundary.

## When to Use

Users ask about earlier observations by known terms.

## When Not to Use

An exact keyed store lookup returns the known fact without ranking.
