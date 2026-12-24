# Streaming Responses

**Available** · `streaming-responses`

## Problem Statement

A user can see partial text before the provider has produced a complete result.

## Technical Background

The runtime consumes ordered events. Text deltas and the terminal outcome carry different evidence.

## Pattern Overview

The execution engine admits the selected model profile and normalizes its outcome for the console.

## Architecture Diagram

```mermaid
flowchart LR
    A["LlmIntegrationDemos"] --> B["PatternExecutionEngine"] --> C["IChatProvider stream"] --> D["ChatUpdate events"] --> E["PatternExecutionEngine metrics"]
```

## Implementation Walkthrough

Run the streaming model and inspect first-text time and chunk count. With fixture-text the capability check rejects dispatch.

## Relevant Source Files

- [LlmIntegrationDemos.cs](../../src/AIEngineeringPatterns.Patterns/LlmIntegration/LlmIntegrationDemos.cs)
- [ChatContracts.cs](../../src/AIEngineeringPatterns.Core/Runtime/ChatContracts.cs)
- [PatternExecutionEngine.cs](../../src/AIEngineeringPatterns.Core/Runtime/PatternExecutionEngine.cs)
- [DeterministicMockProvider.cs](../../src/AIEngineeringPatterns.Patterns/LlmIntegration/DeterministicMockProvider.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Streaming Responses** under **LLM Integration** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run streaming-responses --json
```

Omit `--json` to see streamed fragments. Add `--model fixture-text` to observe capability rejection before dispatch. [Live execution](../GETTING_STARTED.md#live-execution)

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "Least privilege limits what a component can access, reducing the impact of mistakes and misuse.",
  "metrics": {
    "responseChunks": 3,
    "usage": {
      "source": "simulated"
    }
  }
}
```

## Testing

The engine tests exercise completion, capability rejection and stream outcomes. The provider contract suite covers the HTTP mappings using local fixtures.

```sh
dotnet test AIEngineeringPatterns.slnx -c Release --no-build --filter "FullyQualifiedName~ExecutionEngineTests|FullyQualifiedName~ProviderContractTests"
```

[ExecutionEngineTests.cs](../../tests/AIEngineeringPatterns.Tests/Runtime/ExecutionEngineTests.cs) · [ProviderContractTests.cs](../../tests/AIEngineeringPatterns.Tests/Providers/ProviderContractTests.cs)

## Advantages and Disadvantages

The UI can show progress before completion. Consumers must model partial data and terminal failure explicitly.

## Security Considerations

Validate completion before using streamed data for an action. Cancellation reaches provider enumeration.

## Performance Considerations

First-text time measures the first nonempty fragment. Total time includes consumption and final outcome handling.

## Common Mistakes

Equating a received fragment with a completed response or an individual model token distorts results.

## When to Use

Present incremental text with explicit completion state.

## When Not to Use

A downstream parser needs a single atomic schema-validated object.
