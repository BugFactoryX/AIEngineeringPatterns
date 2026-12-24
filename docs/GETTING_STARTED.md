# Getting started

Install Git and a stable .NET 10 SDK in the feature band in [global.json](../global.json). After restore and build, the catalog and fixture demonstrations require no internet connection. Local MCP demonstrations can use loopback HTTP. [Contributor verification](../CONTRIBUTING.md#verification) lists the local documentation and source checks.

```sh
dotnet restore AIEngineeringPatterns.slnx --locked-mode --configfile NuGet.Config -p:NuGetAudit=true -p:NuGetAuditMode=all
dotnet build AIEngineeringPatterns.slnx -c Release --no-restore
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build
```

Use the arrow keys to navigate, Enter to select, and Back to return. Open an Available pattern to read its standalone guide and choose an offline model or configure an eligible live run. Ctrl+C cancels the command.

## CLI mode

| Command | Output |
| --- | --- |
| `aipatterns --help` | Usage. With redirected input or output, no arguments also show help. |
| `aipatterns list` or `aipatterns --list` | Stable tab-separated catalog. The columns are `id`, `name`, `categories`, and `status`. |
| `aipatterns list --category <id> [--json]` | Filtered catalog. JSON is also available for the full catalog. IDs are matched case-insensitively. |
| `aipatterns docs <pattern-id> [--plain]` | Pattern metadata and packaged documentation. |
| `aipatterns run <pattern-id> [--json]` | Run an Available demonstration with the default offline fixture. |
| `aipatterns run --all [--json]` | Run all Available scenarios offline, in catalog order. |

After [publishing](#publish), add the output directory to your command search path, or replace `aipatterns` in the examples with `dotnet artifacts/publish/console/aipatterns.dll` from the repository root.

For a build without publishing, use `dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build --` followed by the same options. The result and help go to stdout. Usage errors and live preflight diagnostics use stderr. Exit codes are 0 for success, 1 for execution failure or an unsuccessful terminal model outcome, 2 for invalid usage, 3 for rejected admission, and 130 for cancellation.

## Offline execution

```sh
aipatterns run provider-abstraction
aipatterns run model-adapter --json
aipatterns run streaming-responses
aipatterns run prompt-optimization --json
aipatterns run invalid-output-recovery
aipatterns run sequential-tool-calling
aipatterns run human-approval-before-tool-execution --approve-tool simulate_reservation:KIT-1042
aipatterns run --all --json
```

The default model is `fixture-stream`. Select `--model fixture-text` to demonstrate the streaming capability rejection. Both are fixtures with deterministic model results and simulated token usage. Elapsed times measure the local run. The Tool Calling examples use synthetic inventory and report call, validation, approval, and execution evidence. Without explicit approval, the reservation lesson records a denial and dispatches no tool.

## Live execution

Use `--mode live` together with `--provider`, `--model`, and `--profile`. Choose `text` for buffered responses, `streaming` to declare streaming support, `json` to declare JSON object mode, `structured` to declare JSON object and schema support, or `tools` for buffered native tool calls. These are operator declarations about the selected endpoint and model. The menu asks for confirmation before dispatch. A CLI invocation without `--plan` can send real requests and incur costs.

| Provider ID | Endpoint and credentials |
| --- | --- |
| `openai` | Fixed official API endpoint. Set `OPENAI_API_KEY` in the process environment. |
| `ollama` | Defaults to `http://127.0.0.1:11434/` and uses native `api/chat`. Select an already-installed model. An optional remote endpoint and `AIPATTERNS_OLLAMA_API_KEY` are provider-specific. |
| `openai-compatible` | Explicit API base URI with the appropriate path such as `http://localhost:8000/v1/`. The adapter sends `max_tokens`. Streaming requires SSE with a finish reason and `[DONE]`. JSON and schema modes use `response_format`. Set an optional, endpoint-specific `AIPATTERNS_COMPATIBLE_API_KEY`. |

Custom endpoints must be HTTPS or loopback HTTP. The built-in transport connects directly for loopback addresses, so the system proxy does not receive local requests. Remote HTTPS requests can use the configured proxy. The live CLI defaults to one request. Prompt Chaining, Prompt Optimization, Invalid Output Recovery, and single-round tool demonstrations require `--max-requests 2`. Sequential Tool Calling requires `--max-requests 3`. The approved provider profile must support native tool calls on the selected endpoint. The repair step runs only after a completed response fails local validation. Defaults are 1,024 estimated input tokens and 128 maximum output tokens per request, with a 30-second deadline for the whole run. Set `--max-input-tokens`, `--max-output-tokens`, and `--timeout-seconds` to authorize different limits within the runtime bounds. Use `--context-window-tokens` when you know the model's total context ceiling.

For a remote endpoint provide a dated price quote using `--max-cost-usd`, `--input-usd-per-million`, `--output-usd-per-million`, and `--rates-date YYYY-MM-DD`. The client reserves an estimate based on both per-request token limits, the maximum scenario request count, and the quote. Actual service usage and charges depend on the provider. Reported token figures drive the resulting cost estimate, which remains unknown when usage is unavailable.

Preview a local Ollama profile without dispatching a request or reading a secret.

```sh
aipatterns run streaming-responses --mode live --provider ollama --model MODEL_ID --profile streaming --plan --json
```

Replace `MODEL_ID` with the actual model and omit `--plan` only when intentionally executing on a configured endpoint. The compatibility tests use synthetic HTTP rather than calling a billed endpoint. [OpenAI pricing](https://developers.openai.com/api/docs/pricing) · [OpenAI structured outputs](https://developers.openai.com/api/docs/guides/structured-outputs) · [OpenAI function calling](https://developers.openai.com/api/docs/guides/function-calling) · [Ollama structured outputs](https://docs.ollama.com/capabilities/structured-outputs) · [Ollama tool calling](https://docs.ollama.com/capabilities/tool-calling)

## Local MCP

In the Model Context Protocol category, select a pattern, peer, transport, and protocol revision. Results show the negotiated capabilities, local peer and SDK versions, and the selected scenario's evidence. The catalog peer offers a prompt, while the reference peer publishes tools and resources.

```sh
aipatterns run mcp-client --server reference --transport http --protocol 2026-07-28
aipatterns run mcp-capability-negotiation
aipatterns run mcp-tool-execution --transport stdio
aipatterns run mcp-permission-boundaries --approve-tool catalog/lookup_product:KIT-1042
```

The packaged `aipatterns-mcp-client` executable also browses the local catalog. It accepts a peer, transport, and revision family such as `catalog http discover`. The client starts its own loopback server or launches the packaged `aipatterns-mcp-server` over STDIO. For a manually started HTTP server, supply distinct 256-bit secrets through `AIPATTERNS_MCP_BROWSE_TOKEN` and `AIPATTERNS_MCP_READ_TOKEN` as 64 hexadecimal characters. The listener prints its loopback endpoint. Keep the token values in the launching environment.

The distribution uses the .NET 10 and ASP.NET Core 10 shared frameworks. The local MCP lessons use synthetic data and a deterministic model fixture for the model-proposed tool call. [MCP lessons](patterns/model-context-protocol.md) · [Compatibility and boundaries](ARCHITECTURE.md#local-mcp-integration)

## Local retrieval

Select a Retrieval-Augmented Generation lesson in the menu and enter a question or accept the built-in example. The demo shows chunk boundaries, query terms, scores, ranking, model context, citations, and elapsed time. Choose **Run and show the source documents and chunks** to view the original text, or pass `--show-sources` in the CLI. Supply a question about Harbor kit stock, Trail kit dispatch, or repair desk opening hours to inspect a different result.

```sh
aipatterns run basic-rag --question "Trail warranty months" --show-sources
aipatterns run reranking --json
aipatterns run retrieval-evaluation --json
```

The lessons use the packaged synthetic Markdown and an in-memory index. The embedding and answer providers are deterministic fixtures. Retrieval evaluation scores that exact corpus and its fixed labels. [Retrieval lessons](patterns/retrieval-augmented-generation.md) · [Retrieval and citation boundaries](ARCHITECTURE.md#local-retrieval-and-grounding)

## Context and Memory

Choose a lesson in the Context and Memory category. The result shows the session ID, turn order, active facts, memory matches, before and after token estimates, and actual elapsed time. The fixture reports its token usage as simulated. Choose **Run and show the conversation history** or use `--show-history` to see the original user utterances and the assistant answers rendered from validated outcomes.

```sh
aipatterns run conversation-summarization --show-history
aipatterns run semantic-memory --json
aipatterns run persistent-memory --memory-action save --session workbench
aipatterns run persistent-memory --memory-action resume --session workbench --show-history
aipatterns run persistent-memory --memory-action delete --session workbench
```

The three persistent actions open the same named SQLite session under the active local fixture owner. Save records a turn. Run Resume in another process to use the committed memory. Delete removes the selected session. The default `persistent-memory` demo uses a temporary database. The menu's Session-Based Memory actions share an in-memory store within one application process.

Explicit persistence uses the operating system's per-user local application data directory under `AIEngineeringPatterns/context-memory-v1`. For an isolated fixture run, set `AIPATTERNS_MEMORY_HOME` to an absolute, user-private local directory. The application creates a `context-memory-v1` child there. On Linux and macOS the child must have owner-only permissions. Windows inherits the parent directory permissions and rejects UNC paths and mapped network drives. [Context and Memory lessons](patterns/context-and-memory.md) · [Retention and isolation](ARCHITECTURE.md#conversation-memory)

## Publish

```sh
dotnet publish src/AIEngineeringPatterns.Console -c Release --no-restore -o artifacts/publish/console
dotnet artifacts/publish/console/aipatterns.dll --list
dotnet artifacts/publish/console/aipatterns.dll docs streaming-responses
dotnet artifacts/publish/console/aipatterns.dll run --all --json
```

The framework-dependent distribution includes the catalog, documentation, and required runtime dependency notices. [Verification](../CONTRIBUTING.md#verification) · [Pattern index](PATTERN_INDEX.md)
