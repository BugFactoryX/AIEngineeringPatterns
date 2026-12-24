# Architecture

The offline catalog, CLI, and Spectre.Console menu use the same validated catalog. A registry binds each Available entry to one scenario. The runtime supports buffered and streaming LLM responses, prompt workflows, structured output, and buffered tool calls through deterministic fixtures and explicit live adapters. The same registry also admits local MCP, retrieval, and conversation memory scenarios.

## Project dependencies

```mermaid
flowchart LR
    Console["Console · aipatterns"] --> Core["Core · catalog, chat port, execution engine"]
    Console --> Patterns["Patterns · scenarios, fixture and guides"]
    Console --> Providers["Providers · official OpenAI SDK and HTTP adapters"]
    Patterns --> Core
    Providers --> Core
    Console --> McpClient["Mcp.Client · local peer registry and SDK client"]
    McpClient --> McpServer["Mcp.Server · SDK server and scoped authorization"]
    McpServer --> Patterns
    Tests["xUnit, HTTP fixtures and real local MCP peers"] --> Console
    Tests --> Providers
```

| Project | Responsibility |
| --- | --- |
| [Core](../src/AIEngineeringPatterns.Core/AIEngineeringPatterns.Core.csproj) | Defines catalog and registration rules, model capabilities, admission, budgets, cancellation, and typed outcomes. It uses no vendor SDK. |
| [Patterns](../src/AIEngineeringPatterns.Patterns/AIEngineeringPatterns.Patterns.csproj) | Loads catalog and guide resources. Owns demonstrations, packaged prompts and schemas, local validators, registered synthetic tools, deterministic fixtures, local retrieval, and conversation memory stores. |
| [Providers](../src/AIEngineeringPatterns.Providers/AIEngineeringPatterns.Providers.csproj) | Maps the official ChatClient, OpenAI-compatible HTTP, and native Ollama protocols to the Core port. Resolves distinct credentials only during live execution. |
| [Console](../src/AIEngineeringPatterns.Console/AIEngineeringPatterns.Console.csproj) | Composes the registry and providers, parses CLI options, and renders guides, run results, and errors. |
| [Mcp.Client](../src/AIEngineeringPatterns.Mcp.Client/AIEngineeringPatterns.Mcp.Client.csproj) | Owns approved peer selection, SDK connection lifetime, data bounds, client execution scope, and the governed MCP tool binding. |
| [Mcp.Server](../src/AIEngineeringPatterns.Mcp.Server/AIEngineeringPatterns.Mcp.Server.csproj) | Publishes the synthetic catalog through the official SDK and enforces local authentication, tool scope, input validation, and result validation. |
| [Tests](../tests/AIEngineeringPatterns.Tests/AIEngineeringPatterns.Tests.csproj) | Verifies the registry, runtime, CLI/menu, provider wire contracts, and actual local MCP connections. |

The arrows represent direct project references. The xUnit boundary test checks the declared graph and checks that Core declares no external project, package or assembly reference. [ProjectBoundaryTests.cs](../tests/AIEngineeringPatterns.Tests/Architecture/ProjectBoundaryTests.cs)

## Feature layout

The provider project groups the official OpenAI adapter and the compatible HTTP adapter with their shared protocol in [ChatCompletions](../src/AIEngineeringPatterns.Providers/ChatCompletions/). The [Ollama adapter](../src/AIEngineeringPatterns.Providers/Ollama/OllamaProvider.cs) owns the native request and response shape.

[MemoryDemos](../src/AIEngineeringPatterns.Patterns/ContextAndMemory/MemoryDemos.cs) registers the lessons. [MemoryDialogue](../src/AIEngineeringPatterns.Patterns/ContextAndMemory/MemoryDialogue.cs) coordinates the turns, model context and evidence. The [memory stores](../src/AIEngineeringPatterns.Patterns/ContextAndMemory/Storage/) share a scoped snapshot contract with [storage tests](../tests/AIEngineeringPatterns.Tests/ContextAndMemory/Storage/MemoryStoreTests.cs). The [vector store](../src/AIEngineeringPatterns.Patterns/Retrieval/InMemoryVectorStore.cs) and [retrieval vocabulary](../src/AIEngineeringPatterns.Patterns/Retrieval/RagVocabulary.cs) support both document search and memory retrieval.

## Startup and documentation

`Program` loads the embedded catalog and binds it to the explicitly registered scenarios. `docs` resolves a catalog ID, then reads relevant category notes and, for an Available pattern, the packaged `Docs/patterns/<pattern-id>.md` from the application base directory. The guide loader checks its title against the catalog and supplies the body to both interfaces. Working directory and CLI flags do not change the document lookup root.

[PatternDocumentation.cs](../src/AIEngineeringPatterns.Patterns/Documentation/PatternDocumentation.cs) resolves standalone guides. The [Patterns project](../src/AIEngineeringPatterns.Patterns/AIEngineeringPatterns.Patterns.csproj) owns resource copying. The [Console project](../src/AIEngineeringPatterns.Console/AIEngineeringPatterns.Console.csproj) ships the [third-party notices](../licenses/THIRD-PARTY-NOTICES.txt). xUnit verifies the built console entry point and packages. CI also runs the published console offline.

## Admitted execution

```mermaid
sequenceDiagram
    participant UI as Menu or CLI
    participant Engine as PatternExecutionEngine
    participant Adapter as Selected IChatProvider
    participant Admission as RunPlanAdmission
    UI->>Engine: Prepare scenario, mode, profile and limits
    Engine->>Admission: Check capability and bounded configuration
    Admission-->>Engine: Admitted run plan or policy outcome
    Engine-->>UI: Safe plan or typed admission error
    UI->>Engine: Execute admitted plan
    loop Admitted model request budget
        Engine->>Adapter: Buffered or streaming request and optional response format
        Adapter-->>Engine: Text or deltas and terminal status
        Engine->>Engine: Evaluate locally and check any next prompt
    end
    Engine-->>UI: Result, usage provenance and local metrics
```

Unknown required capabilities stop admission. A Live plan confirms the endpoint and model, estimates request input, checks any declared context window, and checks quoted cost bounds for remote endpoints. Offline chat resolves the mock without opening a model network transport. Local MCP can use an authenticated loopback HTTP connection between synthetic peers. One linked deadline covers every step. Before each dispatch the engine checks the prompt estimate, required capability, and configured context limit. Price reservation covers every request the scenario can dispatch. The transport bypasses proxies for loopback. Live HTTP redirects, cookies, and SDK retries are disabled. Non-success HTTP responses are mapped by status and disposed without buffering an error body. The compatible protocol requires the documented request fields and terminal marker.

The console displays response text, local elapsed time, streaming first-text time, and usage provenance. Prompt and output workflows record step revisions and fingerprints, assessment outcomes, and any validated or evaluated value. The published output avoids credentials and raw upstream errors. Separate experiments will qualify actual endpoint behavior. [Provider setup](GETTING_STARTED.md#live-execution) · [Decision records](adr/README.md)

## Tool execution

The model proposes a registered tool. The host checks the offer, validates JSON against the input schema, and enforces the round's scope. A simulated write also requires approval bound to the run, operation, target, argument fingerprint, and expiration. Validated results return to the model through correlated tool messages. Expected policy rejections can be summarized in the final answer without a tool dispatch.

Each tool operation shares the run deadline and has its own time and attempt limits. Registered tool and approval callbacks observe cancellation and finish their cleanup before returning control to the runner. Parallel batches contain only independent read operations. Equivalent operations reuse a result within the run. Only explicitly transient read failures are retried. Evidence includes validation and approval outcomes, operation identifiers, attempts, elapsed time, and uncertain effects. [Tool Calling lessons](patterns/tool-calling.md)

## Local MCP integration

The server and client pin the official SDK to 2.4.1 and identify the packaged peers as version 1.0.0. The profile requests one exact protocol revision. The client checks the negotiated revision and peer identity before exposing catalog data. Discovery requires the registered lookup and its exact input and output schemas. Resource and prompt discovery check the identifiers registered for the peer.

| Transport | Protocol | Session |
| --- | --- | --- |
| STDIO | 2025-11-25 | SDK initialization over a child process |
| STDIO | 2026-07-28 | SDK discovery over a child process |
| Streamable HTTP | 2025-11-25 | SDK initialization and a session bound to the authenticated identity |
| Streamable HTTP | 2026-07-28 | SDK discovery with authentication on each stateless request |

HTTP binds IPv4 loopback, validates Host and Origin, and uses separate local bearer credentials for browse and read. The SDK owns transport state and protocol messages. In the initialize profile the client awaits a bounded SDK cancellation notification when a tool request is interrupted. The client confines tool calls to the selected peer, registered tool schema, and synthetic SKU. A discovery session cannot call tools. The approval lesson requests consent for the exact operation and uses a separate execution-scoped connection for the approved read.

The [STDIO client](../src/AIEngineeringPatterns.Mcp.Client/LocalMcpSession.cs) launches the packaged [STDIO host](../src/AIEngineeringPatterns.Mcp.Server/StdioHost.cs) with a reduced environment. The [HTTP host](../src/AIEngineeringPatterns.Mcp.Server/LocalMcpHttpHost.cs) owns the loopback listener and lifecycle. The standalone HTTP server prints its endpoint on stdout. The client owns the packaged STDIO child process directly, and the SDK handles all protocol framing on its standard streams. The discovery probe and initialization share a handshake deadline of 15 seconds for STDIO and eight seconds for loopback HTTP. The STDIO budget includes .NET process startup. Each subsequent request has a five-second default limit. The run deadline and caller cancellation can end any step sooner. Resources and prompts remain display data. [SDK versioning](https://github.com/modelcontextprotocol/csharp-sdk/blob/v2.4.1/docs/versioning.md) · [MCP transport specification](https://modelcontextprotocol.io/specification/2026-07-28/basic/transports)

## Local retrieval and grounding

The host registers a fixed synthetic corpus and assigns workspace, reader access, topic, and publication permissions outside the Markdown. The importer applies the run's workspace and reader scope before parsing. It supports top-level title and section headings with plain text and typed fact lines. Unsupported blocks such as fenced code, lists, and quoted paragraphs reject the document. Chunks preserve source IDs and line ranges. The search result carries the corpus fingerprint and reader scope. Context assembly checks both before selecting evidence, even when two workspaces reuse a document ID.

The optional topic filter narrows the indexed chunks before keyword and vector scoring. The pipeline computes both ranks for comparison and separately measures index preparation, embedding, BM25, cosine search, rank selection, and reranking. Hybrid ranking combines rank positions with reciprocal rank fusion. Contextual indexing adds the source title, section heading, and registered subject. The in-memory index and its synthetic embedding fixture require no model endpoint.

The run passes only a typed subject, field, and authorized citation/value pairs to the existing buffered chat provider. It keeps the original query and Markdown outside the model input. The assembler admits whole facts within a context byte budget and the execution engine's input and context-window limits. Missing or unsupported evidence and conflicting facts among the selected hits lead to an abstention before dispatch. The host checks a response's exact shape, citation ID, and cited value before rendering an answer. Document and chunk text are available as explicitly requested evidence. [Retrieval lessons](patterns/retrieval-augmented-generation.md) · [OWASP prompt injection guidance](https://genai.owasp.org/llmrisk/llm01-prompt-injection/)

## Conversation memory

The host selects a synthetic owner and gives the conversation component a scoped session ID. Both stores address sessions by the owner and session pair. The transcript records input and validated outcomes in turn order. A context window, an extractive summary, and intentional long-term facts are independent projections of that transcript. Keyword and semantic retrieval build a fresh index from completed turns in the requested scope. The model receives a fixed system instruction and a separate typed data message. The host accepts a response that references the newest matching fact in the submitted context, or a supported abstention.

SQLite stores a versioned, bounded session snapshot under the per-user local application data directory by default. The storage boundary rejects relative paths, Windows UNC paths and mapped network drives. On Linux and macOS the store checks the final directory for owner-only permissions. Windows uses the permissions inherited from the local root. An immediate transaction checks the schema and expected revision, applies expiry, and commits the snapshot. The reader rejects duplicate JSON properties and missing required data. A turn is reserved before dispatch and completed after response validation. Reusing the same turn ID replays committed data or surfaces an uncertain reservation. A cancellation or failure after reservation may leave a pending turn for explicit deletion or expiry. An owner may retain up to 32 turns per session, within the store's 64-session limit.

The stores expire sessions seven days after the last write and remove expired records on the next access. The explicit delete action removes the selected scope from the application store. SQLite uses secure deletion for its own pages. Subsequent search builds from the active snapshot. A malformed database, schema, or stored outcome produces a typed failure. [Context and Memory lessons](patterns/context-and-memory.md) · [SQLite transactions](https://learn.microsoft.com/en-us/dotnet/standard/data/sqlite/transactions)
