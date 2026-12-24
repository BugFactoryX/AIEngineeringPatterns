# Token Budget Management

**Available** · `token-budget-management`

## Problem Statement

A run needs a stricter input budget than the provider's nominal context window.

## Technical Background

The builder reserves output and compares a conservative input estimate to the allowed budget.

## Pattern Overview

The offline conversation fixture assembles a scoped active prompt and records completed turns in the selected store.

## Architecture Diagram

```mermaid
flowchart LR
    A["MemoryDemos"] --> X["MemoryDialogue"] --> B["MemoryContextBuilder"] --> C["MemoryContext"] --> D["MemoryChat prompt"]
```

## Implementation Walkthrough

Inspect before and after estimates and the omitted fact count separately from simulated usage.

## Relevant Source Files

- [MemoryDemos.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/MemoryDemos.cs)
- [MemoryDialogue.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/MemoryDialogue.cs)
- [MemoryContextBuilder.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/MemoryContextBuilder.cs)
- [MemoryChat.cs](../../src/AIEngineeringPatterns.Patterns/ContextAndMemory/MemoryChat.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Token Budget Management** under **Context and Memory** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run token-budget-management --json
```

Use `docs token-budget-management` in the same CLI to read the packaged guide.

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
          "inputLimit": 540,
          "reservedOutput": 128,
          "effectiveInput": 540,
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

Budgeting is testable before dispatch. Estimates can differ from provider accounting.

## Security Considerations

Do not treat simulated usage as billing data. Enforce the limit on the actual dispatched input.

## Performance Considerations

Dropping optional facts can reduce input and request cost. The fixture reveals the estimated change only.

## Common Mistakes

Treating an estimate as measured token usage confuses limits with provenance.

## When to Use

A run needs a reproducible bound and sufficient output headroom.

## When Not to Use

A cost analysis requires verified live usage rather than a fixture estimate.
