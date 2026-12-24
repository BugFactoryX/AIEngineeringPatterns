# Conversation Summarization

**Available** · `conversation-summarization`

## Problem Statement

Older conversation facts can matter after their source turns leave the recent window.

## Technical Background

This demo summarizes typed observations deterministically and preserves their source turn numbers.

## Pattern Overview

The offline conversation fixture assembles a scoped active prompt and records completed turns in the selected store.

## Architecture Diagram

```mermaid
flowchart LR
    A["MemoryDemos"] --> X["MemoryDialogue"] --> B["MemoryContextBuilder"] --> C["MemoryContext"] --> D["MemoryChat prompt"]
```

## Implementation Walkthrough

Inspect the compact summary, recover the earlier stock observation and compare with the full transcript.

## Relevant Source Files

- [MemoryDemos.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/MemoryDemos.cs)
- [MemoryDialogue.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/MemoryDialogue.cs)
- [MemoryContextBuilder.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/MemoryContextBuilder.cs)
- [MemoryChat.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/MemoryChat.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Conversation Summarization** under **Context and Memory** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run conversation-summarization --json
```

Use `docs conversation-summarization` in the same CLI to read the packaged guide.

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
        "summary": [
          "Harbor kit storage is 18 °C (turn 2)",
          "Harbor kit stock is 12 units (turn 3)",
          "Trail kit warranty lasts 18 months (turn 4)"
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

A compact summary carries selected facts forward. It necessarily omits conversational detail.

## Security Considerations

Keep summaries as untrusted context data under System policy. Leave original turns intact.

## Performance Considerations

Local projection produces a small summary without another model request.

## Common Mistakes

Writing the summary back over the history prevents later audit or alternative summarization.

## When to Use

Earlier typed facts matter more than exact wording in the active context.

## When Not to Use

The next task needs complete quotes or the evidence is not representable by the summary.
