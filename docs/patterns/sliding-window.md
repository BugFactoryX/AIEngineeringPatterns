# Sliding Window

**Available** · `sliding-window`

## Problem Statement

A conversation accumulates more turns than the model should see on every request.

## Technical Background

MemoryContextBuilder selects a bounded recent window from the saved turn order.

## Pattern Overview

The offline conversation fixture assembles a scoped active prompt and records completed turns in the selected store.

## Architecture Diagram

```mermaid
flowchart LR
    A["MemoryDemos"] --> X["MemoryDialogue"] --> B["MemoryContextBuilder"] --> C["MemoryContext"] --> D["MemoryChat prompt"]
```

## Implementation Walkthrough

Compare the full transcript with the last two completed turns considered for the next context.

## Relevant Source Files

- [MemoryDemos.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/MemoryDemos.cs)
- [MemoryDialogue.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/MemoryDialogue.cs)
- [MemoryContextBuilder.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/MemoryContextBuilder.cs)
- [MemoryChat.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/MemoryChat.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Sliding Window** under **Context and Memory** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run sliding-window --json
```

Use `docs sliding-window` in the same CLI to read the packaged guide.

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
        "windowCandidateTurns": [
          5,
          6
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

A recent window is simple and bounded. It can miss relevant facts in older turns.

## Security Considerations

Select recent turns only from the active authorized session.

## Performance Considerations

The working context grows with the configured window instead of every completed turn.

## Common Mistakes

Deleting earlier records while sliding the active window destroys history.

## When to Use

Recent conversation carries most relevant details and full history must remain available.

## When Not to Use

Long-range facts are required frequently and there is no retrieval or summary path.
