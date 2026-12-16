# Learning guide

Build and publish the application first. The exercises use the offline CLI and synthetic data. Switch to the Spectre.Console menu to inspect the same pattern guides and run evidence interactively. [Getting started](GETTING_STARTED.md)

| Step | Run and compare | Inspect |
| --- | --- | --- |
| 1. Observe the runtime | [Provider Abstraction](patterns/provider-abstraction.md) and [Streaming Responses](patterns/streaming-responses.md) | Compare a buffered result with text fragments. Run streaming with `--model fixture-text` to see admission reject an unsupported operation. |
| 2. Change the prompt | [Zero-Shot Prompting](patterns/zero-shot-prompting.md) and [Few-Shot Prompting](patterns/few-shot-prompting.md) | Compare input roles for the same synthetic answer, then look at revision and step evidence in [Prompt Optimization](patterns/prompt-optimization.md). |
| 3. Apply an output contract | [JSON Schema Validation](patterns/json-schema-validation.md), [Deterministic Business Validation](patterns/deterministic-business-validation.md) and [Invalid Output Recovery](patterns/invalid-output-recovery.md) | Read the first failure code in the repair lesson. Identify which checks need a schema and which need order facts. |
| 4. Trace a tool decision | [Sequential Tool Calling](patterns/sequential-tool-calling.md) and [Tool Execution Authorization](patterns/tool-execution-authorization.md) | Trace the approved SKU lineage across rounds. Find the denied proposal that causes no attempted execution. |
| 5. Cross a protocol boundary | [MCP Capability Negotiation](patterns/mcp-capability-negotiation.md) and [MCP Permission Boundaries](patterns/mcp-permission-boundaries.md) | Compare the negotiated session modes and observe what the default browse scope allows. |
| 6. Ground an answer | [Hybrid Search](patterns/hybrid-search.md), [Citation Grounding](patterns/citation-grounding.md) and [Retrieval Evaluation](patterns/retrieval-evaluation.md) | Compare first-pass and reranked hits, find the actual citation line and check the measured fixture metrics. |
| 7. Resume a conversation | [Sliding Window](patterns/sliding-window.md), [Token Budget Management](patterns/token-budget-management.md) and [Persistent Memory](patterns/persistent-memory.md) | Compare history with the active context. Save and resume the documented synthetic SQLite session in separate processes, then delete it. |

Check your interpretation against the linked tests and the implementation walkthrough in each guide. In an offline result the token counts are simulated, the fixture's answer is deterministic, and elapsed time measures that local run.

[Pattern comparison](PATTERN_COMPARISON.md) · [Full catalog](PATTERN_INDEX.md)
