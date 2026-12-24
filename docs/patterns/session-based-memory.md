# Session-Based Memory

**Available** · `session-based-memory`

## Problem Statement

Later requests need a way to continue the same named conversation.

## Technical Background

InMemorySessionStore scopes a session by owner and ID for the lifetime of the process.

## Pattern Overview

The offline conversation fixture assembles a scoped active prompt and records completed turns in the selected store.

## Architecture Diagram

```mermaid
flowchart LR
    A["MemoryDemos"] --> X["MemoryDialogue"] --> B["ConversationMemory"] --> C["InMemorySessionStore"]
```

## Implementation Walkthrough

Follow the two requests and reopen the same in-process session. The menu exposes save and resume for a named session.

## Relevant Source Files

- [MemoryDemos.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/MemoryDemos.cs)
- [MemoryDialogue.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/MemoryDialogue.cs)
- [InMemorySessionStore.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/Storage/InMemorySessionStore.cs)
- [MemoryChat.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/MemoryChat.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Session-Based Memory** under **Context and Memory** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run session-based-memory --json
```

Use `docs session-based-memory` in the same CLI to read the packaged guide.

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "Harbor kit stock is 12 units (turn 6).",
  "value": {
    "storage": "inMemory",
    "completedTurns": 7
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

Application state survives between turns in one process. Its lifetime follows that process.

## Security Considerations

Use the full owner and session scope for every store operation.

## Performance Considerations

In-memory reads avoid disk I/O. Old sessions still need an explicit lifetime boundary.

## Common Mistakes

Expecting in-memory state to survive a restart creates a recovery gap.

## When to Use

The experience is intentionally ephemeral and stays within one process.

## When Not to Use

The user expects a conversation to survive a full application shutdown.
