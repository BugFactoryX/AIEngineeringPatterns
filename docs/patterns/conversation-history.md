# Conversation History

**Available** · `conversation-history`

## Problem Statement

Multi-turn chat needs a complete record independent of what fits into the current model request.

## Technical Background

The session store keeps ordered user inputs and validated outcomes. The application renders the assistant answer from each outcome.

## Pattern Overview

The offline conversation fixture assembles a scoped active prompt and records completed turns in the selected store.

## Architecture Diagram

```mermaid
flowchart LR
    A["MemoryDemos"] --> X["MemoryDialogue"] --> B["ConversationMemory"] --> C["IMemoryStore"]
```

## Implementation Walkthrough

Observe two requests append turns after seeded history. Use the transcript option to see user utterances and rendered answers.

## Relevant Source Files

- [MemoryDemos.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/MemoryDemos.cs)
- [MemoryDialogue.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/MemoryDialogue.cs)
- [ConversationMemory.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/ConversationMemory.cs)
- [MemoryChat.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/MemoryChat.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Conversation History** under **Context and Memory** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run conversation-history --json
```

Append `--show-history` to opt in to user utterances and rendered assistant answers.

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "Harbor kit stock is 12 units (turn 6).",
  "value": {
    "storage": "inMemory",
    "completedTurns": 7,
    "conversationHistory": [
      {
        "order": 1,
        "turnId": "trail-stock"
      },
      {
        "order": 2,
        "turnId": "harbor-temperature"
      },
      {
        "order": 3,
        "turnId": "harbor-count"
      },
      {
        "order": 4,
        "turnId": "trail-warranty"
      },
      {
        "order": 5,
        "turnId": "trail-dispatch"
      },
      {
        "order": 6,
        "turnId": "remember-harbor"
      },
      {
        "order": 7,
        "turnId": "recall-harbor"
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
