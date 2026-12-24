# Persistent Memory

**Available** · `persistent-memory`

## Problem Statement

An in-process store cannot recover a saved conversation after a restart.

## Technical Background

SqliteSessionStore persists scoped completed turns and distinguishes replay from interrupted work.

## Pattern Overview

The offline conversation fixture assembles a scoped active prompt and records completed turns in the selected store.

## Architecture Diagram

```mermaid
flowchart LR
    A["MemoryDemos"] --> X["MemoryDialogue"] --> B["ConversationMemory"] --> C["SqliteSessionStore"]
```

## Implementation Walkthrough

The fixture reopens a temporary store between turns. Use separate save and resume CLI invocations to observe recovery across processes.

## Relevant Source Files

- [MemoryDemos.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/MemoryDemos.cs)
- [MemoryDialogue.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/MemoryDialogue.cs)
- [SqliteSessionStore.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/Storage/SqliteSessionStore.cs)
- [MemoryChat.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/MemoryChat.cs)
- [ConversationMemory.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/ConversationMemory.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Persistent Memory** under **Context and Memory** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run persistent-memory --json
```

For process-to-process persistence, follow the separate `save`, `resume`, and `delete` commands in [Context and Memory](../GETTING_STARTED.md#context-and-memory).

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "Harbor kit stock is 12 units (turn 6).",
  "value": {
    "storage": "sqlite",
    "completedTurns": 7,
    "restoredCompletedTurns": 6
  }
}
```

## Testing

The memory runtime and store suites check budget, order, retention and scope. Process-level tests check separate invocations of the SQLite lesson.

```sh
dotnet test AIEngineeringPatterns.slnx -c Release --no-build --filter "FullyQualifiedName~MemoryRuntimeTests|FullyQualifiedName~MemoryStoreTests|FullyQualifiedName~CliProcessTests"
```

[MemoryRuntimeTests.cs](../../tests/AIEngineeringPatterns.Tests/ContextAndMemory/MemoryRuntimeTests.cs) · [MemoryStoreTests.cs](../../tests/AIEngineeringPatterns.Tests/ContextAndMemory/Storage/MemoryStoreTests.cs) · [CliProcessTests.cs](../../tests/AIEngineeringPatterns.Tests/Console/CliProcessTests.cs)

## Advantages and Disadvantages

Committed turns can be recovered and replayed. File lifecycle, retention and corrupt state now need policy.

## Security Considerations

Use synthetic data in the teaching store, scope every record, and follow the documented retention and deletion controls.

## Performance Considerations

Reads and atomic writes add I/O. A replay returns a stored result without a fresh model request.

## Common Mistakes

Retrying an interrupted reservation as though it never took place can duplicate an unknown outcome.

## When to Use

A scoped synthetic conversation must survive the application process.

## When Not to Use

The deployment requires a shared distributed store or policies this local teaching database does not offer.
