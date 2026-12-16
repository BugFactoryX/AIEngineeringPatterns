# Streaming Responses

## Problem statement

A receiver can show text before a chat request completes. It must still distinguish a completed result from a truncated transport or a refusal.

## Architecture and implementation

```mermaid
flowchart LR
    Provider["Provider stream"] --> Delta["Ordered text fragments"]
    Provider --> End["Terminal outcome and usage"]
    Delta --> Engine["Execution engine and display"]
    End --> Engine
```

The [runtime](../../src/AIEngineeringPatterns.Core/Runtime/PatternExecutionEngine.cs) records first-text and total elapsed times, shows text fragments as they arrive, and accepts a terminal event only once. The deterministic provider emits three fixed fragments and an explicit completion.

## Execution

Run `aipatterns run streaming-responses` to see the fragments and the final metrics. Use `--model fixture-text` to demonstrate a capability rejection before dispatch. A live run requires the [streaming profile](../GETTING_STARTED.md#live-execution). JSON output gives one final result instead of interleaving fragments with the JSON document.

## Evidence and trade-off

Fixture and protocol tests separate missing terminal markers, cancellation, refusal, and output limits. Simulated usage never amounts to a live provider measurement. First-text milliseconds measure local observation of a nonempty fragment, which is not guaranteed to be a single model token.
