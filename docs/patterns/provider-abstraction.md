# Provider Abstraction

## Problem statement

A demonstration that calls a vendor client directly must change when the provider changes. This pattern gives the lesson a chat contract for its input messages and normalized result. The application chooses the adapter at the composition boundary.

## Architecture and implementation

```mermaid
flowchart LR
    Run["Pattern execution engine"] --> Port["IChatProvider"]
    Port --> Fixture["Deterministic fixture"]
    Port --> Live["Selected live adapter"]
```

[The scenario](../../src/AIEngineeringPatterns.Patterns/LlmIntegration/LlmIntegrationDemos.cs) submits a fixed System/User message pair. The [runtime](../../src/AIEngineeringPatterns.Core/Runtime/PatternExecutionEngine.cs) admits the model profile, estimates the input, reserves the budget, and asks the selected provider for one completion. Vendor configuration stays outside the pattern.

## Execution

Run the offline fixture with `aipatterns run provider-abstraction`. Its response starts with “Least privilege” and has simulated usage. Switch fixture models with `--model fixture-text`. For an approved live endpoint, use the [live invocation](../GETTING_STARTED.md#live-execution) with this same pattern ID. A live result is qualified only for the endpoint and model actually exercised.

## Evidence and trade-off

The offline xUnit tests check the run result and the adapter contracts using local protocol fixtures. Sharing a port makes the lesson portable while preserving explicit capability and usage differences. A vendor-only feature needs its own contract when the common subset cannot express it.
