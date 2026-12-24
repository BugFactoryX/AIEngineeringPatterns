# Pattern index

Use [Getting started](GETTING_STARTED.md#cli-mode) to list or filter the catalog. The [versioned catalog data](../src/AIEngineeringPatterns.Patterns/Catalog/catalog.json) records every entry and stable ID. A shared entry can belong to more than one category. Seventy-three entries are **Available** across LLM Integration, Prompt Engineering, Structured Output, Tool Calling, Model Context Protocol, Retrieval-Augmented Generation, and Context and Memory. An entry stays **Planned** until it has a runner, guide, and applicable tests.

Each category section links to its runnable lessons. Every Available ID has a standalone guide in the distribution. For any catalog entry, `aipatterns docs <pattern-id>` opens its packaged documentation.

## LLM Integration

A model client needs a visible request and response boundary. Use the runnable [Provider Abstraction], [Model Adapter], and [Streaming Responses] demos to compare buffered and streamed execution with the same deterministic fixture. The remaining integrations are planned.

[Provider Abstraction]: patterns/provider-abstraction.md
[Model Adapter]: patterns/model-adapter.md
[Streaming Responses]: patterns/streaming-responses.md

## Prompt Engineering

Prompt changes can alter behavior even when the code stays the same. Run the [Prompt Engineering lessons](patterns/prompt-engineering.md) to render templates, compare revisions, assemble context, and chain model responses. Prompt Chaining also appears in the AI Agents category because a fixed sequence can be hosted as a workflow.

## Structured Output

Structured data requires both a valid output shape and correct business values. Run the [Structured Output lessons](patterns/structured-output.md) to parse responses, validate them against a schema, recover malformed output, and apply business checks. Output Validation also contributes to the AI Security and Guardrails lessons.

## Tool Calling

The [Tool Calling lessons](patterns/tool-calling.md) treat each model tool request as a proposal. Run the synthetic catalog examples to observe local discovery, validation, authorization, deduplication, deadline handling, and human approval.

## Model Context Protocol

The [Model Context Protocol lessons](patterns/model-context-protocol.md) use the official .NET SDK and local synthetic peers. They cover STDIO, Streamable HTTP, capability negotiation, resource and prompt discovery, scoped execution, and independent peer sessions.

## Retrieval-Augmented Generation

The [retrieval lessons](patterns/retrieval-augmented-generation.md) index a versioned synthetic corpus with fixed relevance labels. They exercise keyword, vector, and hybrid retrieval, query transformations, scoped filtering, reranking, contextual indexing, bounded context assembly, and validated citations. The evaluator reports measured fixture outcomes for each search profile.

## AI Agents

The shared [Prompt Chaining](patterns/prompt-chaining.md) lesson demonstrates a fixed workflow with a validated intermediate result.

The planned examples compare a fixed workflow with a bounded agent loop on an educational task. They cover routing, orchestration, handoff, human approval, and cancellation. The application controls the action scope and iteration, time, token, and tool budgets.

## Context and Memory

The [Context and Memory lessons](patterns/context-and-memory.md) run synthetic conversations with ordered history, bounded model context, summaries, and scoped retrieval. Each session belongs to one fixture owner. The persistent lesson reopens SQLite and replays committed turns by ID.

## AI Evaluation and Testing

The planned examples introduce fixed datasets and deterministic oracles, then repeat live trials for allowed and qualified configurations. They distinguish evidence from a fixture, application behavior, and measured model quality. Reports show scoring coverage and unresolved outcomes.

## AI Performance and Cost

The planned examples show budget reservation, request batching, streaming measurements, bounded retries and caching. Measured, estimated, simulated, and unknown usage are recorded separately. Any live cost estimate specifies the tariff and its date.

## AI Security and Guardrails

The shared [Output Validation](patterns/output-validation.md) lesson checks JSON syntax, schema compliance and business rules before accepting a ticket route.

The planned examples exercise least-privilege tools, untrusted input and output, redaction, isolation, and approval using synthetic fixtures. A guardrail provides a specific control whose effect is independently verified. An application must also validate the authorization and business effects of operations.

## AI Observability

The planned examples report execution stages, latency, request correlation, usage, and failures with bounded metadata. Sensitive prompt, response, and document text stay outside default diagnostic output. A later OpenTelemetry profile will demonstrate opt-in export.

## Advanced AI Engineering

These optional planned demonstrations cover platform-specific support such as local inference, multimodal inputs, model tuning, and quantization. They depend on separately qualified tools, model rights, data rights, and resource limits.

## Project documentation

[Roadmap](ROADMAP.md) · [Documentation](README.md)
