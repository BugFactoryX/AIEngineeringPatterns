# User Context Isolation

**Available** · `user-context-isolation`

## Problem Statement

Identical session IDs can exist for different users and must never merge histories.

## Technical Background

The memory stores use the owner and session pair to select records for reads and writes.

## Pattern Overview

The offline conversation fixture assembles a scoped active prompt and records completed turns in the selected store.

## Architecture Diagram

```mermaid
flowchart LR
    A["MemoryDemos"] --> X["MemoryDialogue"] --> B["ConversationMemory"] --> C["IMemoryStore"]
```

## Implementation Walkthrough

Start a foreign owner with the same ID and a fresh session for the active owner. Verify that writes leave the active history unchanged.

## Relevant Source Files

- [MemoryDemos.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/MemoryDemos.cs)
- [MemoryDialogue.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/MemoryDialogue.cs)
- [ConversationMemory.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/ConversationMemory.cs)
- [MemoryChat.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/MemoryChat.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **User Context Isolation** under **Context and Memory** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run user-context-isolation --json
```

Use `docs user-context-isolation` in the same CLI to read the packaged guide.

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "Harbor kit stock is 12 units (turn 6).",
  "value": {
    "storage": "inMemory",
    "completedTurns": 7,
    "isolation": {
      "newSessionEmpty": true,
      "otherOwnerStartedEmpty": true,
      "ownHistorySurvivedOtherOwnerWrite": true
    }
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

Explicit scope prevents collisions. Every store implementation must apply it consistently.

## Security Considerations

Fail closed across user and session boundaries and avoid exposing foreign text in evidence.

## Performance Considerations

Scope selection avoids scanning data that belongs to a different owner or session in the store.

## Common Mistakes

Using the public session ID alone permits records to cross users.

## When to Use

Multiple users or conversation sessions share a process or persistence backend.

## When Not to Use

A standalone one-shot fixture has no persisted state or session identity.
