# Context Window Management

**Available** · `context-window-management`

## Problem Statement

The input must leave room for the planned output within the model's total context.

## Technical Background

The context builder combines the model window and reserved output with the request input cap.

## Pattern Overview

The offline conversation fixture assembles a scoped active prompt and records completed turns in the selected store.

## Architecture Diagram

```mermaid
flowchart LR
    A["MemoryDemos"] --> X["MemoryDialogue"] --> B["MemoryContextBuilder"] --> C["MemoryContext"] --> D["MemoryChat prompt"]
```

## Implementation Walkthrough

Inspect the effective input limit in the run and see the engine admit the assembled prompt before dispatch.

## Relevant Source Files

- [MemoryDemos.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/MemoryDemos.cs)
- [MemoryDialogue.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/MemoryDialogue.cs)
- [MemoryContextBuilder.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/MemoryContextBuilder.cs)
- [MemoryChat.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/MemoryChat.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Context Window Management** under **Context and Memory** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run context-window-management --json
```

Use `docs context-window-management` in the same CLI to read the packaged guide.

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
          "window": 675,
          "inputLimit": 1024,
          "reservedOutput": 128,
          "effectiveInput": 547,
          "beforeOptimization": 818,
          "afterOptimization": 485,
          "omittedForBudget": 4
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

The policy makes headroom explicit. Conservative estimates can omit usable material.

## Security Considerations

Validate the assembled prompts and use admitted model profiles for the limits.

## Performance Considerations

Packing complete facts adds local work while reducing over-limit provider requests.

## Common Mistakes

Allowing input to use the whole context window leaves no guaranteed output allowance.

## When to Use

An application assembles variable saved data into an admitted model context.

## When Not to Use

The request is a fixed short prompt with no dynamic history.
