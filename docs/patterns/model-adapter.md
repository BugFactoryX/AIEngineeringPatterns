# Model Adapter

**Available** · `model-adapter`

## Problem Statement

Chat APIs represent roles, finish reasons and token counts differently.

## Technical Background

Provider adapters own wire serialization and mapping. Unknown token counts remain unknown in the common response.

## Pattern Overview

The execution engine admits the selected model profile and normalizes its outcome for the console.

## Architecture Diagram

```mermaid
flowchart LR
    A["LlmIntegrationDemos"] --> B["PatternExecutionEngine"] --> C["IChatProvider"] --> D["ChatResponse"]
```

## Implementation Walkthrough

Compare the preserved System and User roles in the fixture with the HTTP adapter tests for native Ollama and Chat Completions.

## Relevant Source Files

- [LlmIntegrationDemos.cs](../../src/AIEngineeringPatterns.Patterns/LlmIntegration/LlmIntegrationDemos.cs)
- [ChatContracts.cs](../../src/AIEngineeringPatterns.Core/Runtime/ChatContracts.cs)
- [PatternExecutionEngine.cs](../../src/AIEngineeringPatterns.Core/Runtime/PatternExecutionEngine.cs)
- [ChatCompletionsProvider.cs](../../src/AIEngineeringPatterns.Providers/ChatCompletions/ChatCompletionsProvider.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Model Adapter** under **LLM Integration** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run model-adapter --json
```

Compare `inputRoles`, `reportedModel` and `metrics.usage.source` with a qualified adapter. [Live execution](../GETTING_STARTED.md#live-execution)

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "Least privilege limits what a component can access, reducing the impact of mistakes and misuse.",
  "steps": [
    {
      "stage": "response",
      "promptRevision": "v1"
    }
  ],
  "inputRoles": [
    "system",
    "user"
  ]
}
```

## Testing

The engine tests exercise completion, capability rejection and stream outcomes. The provider contract suite covers the HTTP mappings using local fixtures.

```sh
dotnet test AIEngineeringPatterns.slnx -c Release --no-build --filter "FullyQualifiedName~ExecutionEngineTests|FullyQualifiedName~ProviderContractTests"
```

[ExecutionEngineTests.cs](../../tests/AIEngineeringPatterns.Tests/Runtime/ExecutionEngineTests.cs) · [ProviderContractTests.cs](../../tests/AIEngineeringPatterns.Tests/Providers/ProviderContractTests.cs)

## Advantages and Disadvantages

Translation centralizes protocol differences. Each supported endpoint shape needs contract tests.

## Security Considerations

Bound and sanitize provider errors at the adapter. Keep credential and endpoint configuration outside the scenario.

## Performance Considerations

Mapping adds a small local cost. Network and server response time dominate in deployed integrations.

## Common Mistakes

Assuming that all APIs report equivalent token counts yields misleading comparisons.

## When to Use

Normalize common chat operations across protocols.

## When Not to Use

A call site needs protocol-specific response data that the common contract cannot represent.
