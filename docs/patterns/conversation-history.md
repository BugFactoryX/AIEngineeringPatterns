# Conversation History

**Available** · `conversation-history`

## Problem Statement

Multi-turn chat needs a complete record independent of what fits into the current model request.

## Technical Background

The session store keeps ordered completed turns with the original user and assistant messages.

## Pattern Overview

The offline conversation fixture assembles a scoped active prompt and records completed turns in the selected store.

## Architecture Diagram

```mermaid
flowchart LR
    A["MemoryDemos"] --> B["ConversationMemory"] --> C["ISessionStore"]
```

## Implementation Walkthrough

Observe two requests append turns after seeded history. Use the transcript option to see original messages.

## Relevant Source Files

- [MemoryDemos.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/MemoryDemos.cs)
- [ConversationMemory.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/ConversationMemory.cs)
- [MemoryChat.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/MemoryChat.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Conversation History** under **Context and Memory** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run conversation-history --json
```

Append `--show-history` to opt in to original user and assistant messages.

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "Harbor kit stock is 12 units (turn 6).",
  "storage": "inMemory",
  "completedTurns": 7,
  "turnOrder": [
    1,
    2,
    3,
    4,
    5,
    6,
    7
  ]
}
```

## Testing

The memory runtime and store suites check budget, order, retention and scope. Process-level tests check separate invocations of the SQLite lesson.

```sh
dotnet test AIEngineeringPatterns.slnx -c Release --no-build --filter "FullyQualifiedName~MemoryRuntimeTests|FullyQualifiedName~MemoryStoreTests"
```

[MemoryRuntimeTests.cs](../../tests/AIEngineeringPatterns.Tests/ContextAndMemory/MemoryRuntimeTests.cs) · [MemoryStoreTests.cs](../../tests/AIEngineeringPatterns.Tests/ContextAndMemory/MemoryStoreTests.cs)

## Advantages and Disadvantages

A complete history aids replay and review. It can grow beyond what a model request can safely carry.

## Security Considerations

Keep transcript output opt-in and scoped by user and session.

## Performance Considerations

Saving turns adds storage while context assembly estimates only the active request.

## Common Mistakes

Treating the transmitted context as the authoritative history can lose older turns.

## When to Use

An application needs an ordered audit of a synthetic conversation.

## When Not to Use

The workflow is stateless and has no agreed retention requirement.
