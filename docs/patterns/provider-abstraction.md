# Provider Abstraction

**Available** · `provider-abstraction`

## Problem Statement

A demonstration that calls a vendor client directly must change when the provider changes.

## Technical Background

The IChatProvider port translates a provider-independent ChatRequest into a normalized ChatResponse. The composition root supplies the provider instance.

## Pattern Overview

The execution engine admits the selected model profile and normalizes its outcome for the console.

## Architecture Diagram

```mermaid
flowchart LR
    A["LlmIntegrationDemos"] --> B["PatternExecutionEngine"] --> C["IChatProvider"] --> D["ChatResponse"]
```

## Implementation Walkthrough

LlmIntegrationDemos sends the same synthetic System and User messages through the execution engine with the selected model profile. Compare the provider and usage provenance in the result.

## Relevant Source Files

- [LlmIntegrationDemos.cs](../../src/AIEngineeringPatterns.Patterns/LlmIntegration/LlmIntegrationDemos.cs)
- [ChatContracts.cs](../../src/AIEngineeringPatterns.Core/Runtime/ChatContracts.cs)
- [PatternExecutionEngine.cs](../../src/AIEngineeringPatterns.Core/Runtime/PatternExecutionEngine.cs)
- [DeterministicMockProvider.cs](../../src/AIEngineeringPatterns.Patterns/LlmIntegration/DeterministicMockProvider.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Provider Abstraction** under **LLM Integration** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run provider-abstraction --json
```

Compare the same inputs with `--model fixture-text`. For an approved live endpoint, follow [Live execution](../GETTING_STARTED.md#live-execution).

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

A shared vocabulary makes call sites portable. Vendor-specific features need explicit capability and contract extensions.

## Security Considerations

Keep endpoint admission and secrets at the composition boundary. The lesson's message list has no authority to select an endpoint.

## Performance Considerations

The offline run makes one buffered completion. The simulated usage fields provide repeatable evidence for the interface rather than a model measurement.

## Common Mistakes

Checking the provider's name in lesson code reintroduces vendor dependencies. Check declared capabilities during admission.

## When to Use

Reuse a chat workflow across multiple approved backends.

## When Not to Use

A vendor-only operation whose data and semantics need their own interface.
