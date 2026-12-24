# Context Pruning

**Available** · `context-pruning`

## Problem Statement

Repeated observations can fill the active prompt with stale versions of the same fact.

## Technical Background

The projection can keep the newest observation per subject and field without changing persisted history.

## Pattern Overview

The offline conversation fixture assembles a scoped active prompt and records completed turns in the selected store.

## Architecture Diagram

```mermaid
flowchart LR
    A["MemoryDemos"] --> X["MemoryDialogue"] --> B["MemoryContextBuilder"] --> C["MemoryContext"] --> D["MemoryChat prompt"]
```

## Implementation Walkthrough

Compare token estimates before and after pruning and review the source transcript separately.

## Relevant Source Files

- [MemoryDemos.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/MemoryDemos.cs)
- [MemoryDialogue.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/MemoryDialogue.cs)
- [MemoryContextBuilder.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/MemoryContextBuilder.cs)
- [MemoryChat.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/MemoryChat.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Context Pruning** under **Context and Memory** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run context-pruning --json
```

Use `docs context-pruning` in the same CLI to read the packaged guide.

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "Harbor kit stock is 12 units (turn 6).",
  "value": {
    "storage": "inMemory",
    "completedTurns": 7,
    "modelTurns": [
      {
        "turnId": "remember-harbor"
      },
      {
        "turnId": "recall-harbor",
        "budget": {
          "window": 4096,
          "inputLimit": 1024,
          "reservedOutput": 128,
          "effectiveInput": 1024,
          "beforeOptimization": 818,
          "afterOptimization": 736,
          "omittedForBudget": 0
        }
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

Pruning reduces repeated evidence. An earlier value may matter for temporal questions.

## Security Considerations

Keep pruning in the context builder. Saved facts and messages remain within their original scope.

## Performance Considerations

Less repeated context leaves input headroom. The projection still traverses eligible facts.

## Common Mistakes

Applying pruning to the persisted transcript removes historical evidence.

## When to Use

Only the latest value matters to the current answer and context is crowded.

## When Not to Use

The question asks how a value changed over time or needs the exact historical record.
