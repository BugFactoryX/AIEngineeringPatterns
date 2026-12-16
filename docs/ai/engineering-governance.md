# AI engineering governance

These rules apply when the relevant feature is authorized and implemented. The offline catalog exposes planning status and runnable LLM integration, prompt engineering, structured output, tool calling, local MCP, local retrieval, and context and memory lessons. Core C# and repository rules are in the [engineering guidelines](../engineering-guidelines.md).

## Execution and provider controls

- **AI-EXEC-001 · Offline first.** A runnable pattern supplies a deterministic offline fixture path when practical. CI and default learner execution use synthetic inputs and make no paid requests. Label fixture outputs and simulated metrics as simulated. The catalog status describes actual availability.
- **AI-EXEC-002 · Explicit live execution.** Admit a live request only for an explicitly selected mode, provider, model, eligible capability, and approved profile. Check the endpoint, request and token limits, price basis, and deadline before dispatch. A local real model is also live. A preview or plan action avoids live requests.
- **AI-EXEC-003 · Credential ownership.** Keep client credentials in the owning live adapter's approved secret source. Secrets stay out of command arguments, tracked configuration, prompts, diagnostics, and exports. Keep credentials and scopes specific to their intended endpoints.
- **AI-EXEC-004 · Capability management.** Record actual model and transport capabilities with their source and uncertainty. Unknown and unsupported capabilities produce an explicit outcome for a required feature. Preserve distinct streamed, structured, tool, refusal, and partial-result outcomes. Make provider differences observable.
- **AI-EXEC-005 · Budgets.** Propagate cancellation and time limits. Reserve requests, tokens, and cost within the run's approved bounds before dispatch. Count retry, fallback, tool execution, and parallel repeats against compatible limits. Record uncertain usage conservatively with provenance. Isolate provider-specific wire contracts inside adapters.

## Prompts and tools

- **AI-PROMPT-001 · Effective prompt revisions.** Version prompts, allowed variables, rendered instructions, and tool and output schemas. Treat a prompt edit as a behavior change. Cover the packaged prompt and the consuming path in the relevant regression tests.
- **AI-PROMPT-002 · Untrusted content.** Treat user text, model output, retrieved material, and tool and MCP responses as data. Apply deterministic shape, size, scope, and business validation. The application owns instructions, authorization, and effects. Exercise direct and indirect prompt-injection controls with isolated synthetic fixtures.
- **AI-TOOL-001 · Execution authority.** Use explicit tool registration and stable input/output contracts. Validate arguments and permissions at dispatch. Bind human approval to the actual run, operation, and parameters when required. Reuse an observable idempotency key and classify uncertain effects. Check the cancellation, retry, and ownership model before enabling side effects.
- **AI-MCP-001 · Protocol boundaries.** Qualify the exact SDK, peer, transport, capability set, and protocol versions. Keep discovery free of execution effects. Enforce per-server and per-operation authorization locally and at the server. Validate target, resource identifiers, protocol data, and output size. Use least privilege for processes and transport credentials.
- **AI-AGENT-001 · Bounded decisions.** Describe whether a workflow has fixed transitions or model-selected actions. Enforce time, token, iteration, and tool-call limits in the host. Record action and observation summaries, policy outcomes, and stop reasons. Omit private model reasoning from evidence.

## Retrieval and memory

- **AI-RAG-001 · Scope and evidence.** Apply workspace and reader policy before ingestion and scoring. Carry source identity and scope across chunks and indexes. Assemble bounded data projections, validate a returned citation and value against the submitted context, and record abstention when suitable evidence is unavailable. Use labeled synthetic corpora for deterministic retrieval evaluation and qualify live embedding behavior separately.
- **AI-MEM-001 · Session and data lifecycle.** Scope reads, writes, retrieval, deletion, and replay by owner and session. Treat restored content as data. Build bounded projections without modifying source turns. For persistent state, enforce expiry and explicit deletion and report malformed state and uncertain operations as typed failures.

[Retrieval design](../ARCHITECTURE.md#local-retrieval-and-grounding) · [Memory design](../ARCHITECTURE.md#conversation-memory)

## Evaluation, privacy, and observability

- **AI-EVAL-001 · Deterministic qualification.** Unit tests use versioned fixtures and deterministic business oracles. Check the entry point, distinct failure stages, unauthorized operations, and offline behavior. Fixture evidence supports application behavior. A live provider claim requires a separately approved integration run.
- **AI-EVAL-002 · Reproducible live evidence.** Declare prompt and schema versions, dataset and evaluator revision, provider and model, approved runtime config, repetitions, metrics, and thresholds before execution. Report invalid, interrupted, uncertain, and unscored work as applicable. Include sample size and scoring coverage. Use LLM judging as complementary evidence and pair it with suitable objective or human checks.
- **AI-DATA-001 · Privacy.** Use synthetic input by default. Keep data within the authorized scope and send only approved data to the selected destination. Document tenancy, retention, deletion, and access for session data, caches, and exports.
- **AI-OBS-001 · Observability.** Correlate runs, requests, and actions with bounded metadata. Report the source of latency, TTFT, token usage, cost, and quality. Separate measured, estimated, simulated, and unknown values. Keep full prompts, documents, responses, PII, and credentials out of default diagnostic output.

[Qualification](qualification.md) · [Security policy](../../SECURITY.md) · [OWASP GenAI Security Project](https://genai.owasp.org/llm-top-10/) · [MCP specification](https://modelcontextprotocol.io/specification/2025-11-25)
