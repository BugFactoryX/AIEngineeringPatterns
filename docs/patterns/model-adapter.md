# Model Adapter

## Problem statement

Multiple HTTP APIs can express chat with different request options, response fields, and error shapes. A model adapter owns that translation so the runtime can make the same policy decisions for each provider.

## Architecture and implementation

```mermaid
flowchart LR
    Messages["System and User messages"] --> Adapter["Selected model adapter"]
    Adapter --> Wire["Vendor request and response"]
    Adapter --> Result["Text, finish reason, model, and usage"]
```

The [scenario](../../src/AIEngineeringPatterns.Patterns/LlmIntegration/LlmIntegrationDemos.cs) uses a System message for the response format and a User message for the question. The [fixture](../../src/AIEngineeringPatterns.Patterns/LlmIntegration/DeterministicMockProvider.cs) accepts that exact sequence and maps its synthetic reply to the same result used by the live adapters.

## Execution

Run `aipatterns run model-adapter --json` to see the two message roles, the selected adapter, text, usage provenance, and completion result. Use the same ID with an [approved live configuration](../GETTING_STARTED.md#live-execution) to exercise wire mapping on a named provider.

## Evidence and trade-off

Contract tests compare the OpenAI Chat Completions, OpenAI-compatible, and native Ollama request and response shapes using synthetic HTTP. Unknown usage stays unknown. This adapter scope handles text responses and structured execution results. Dedicated tool and schema work belongs to its own pattern stage.
