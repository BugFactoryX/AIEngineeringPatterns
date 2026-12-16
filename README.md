![AIEngineeringPatterns banner with a three-node execution diagram](docs/assets/banner.png)

# AIEngineeringPatterns

Runnable AI Engineering Patterns in **C# and .NET 10**. Follow an LLM request from model capability admission to a typed result, then trace tool execution, SDK-backed MCP, retrieval and conversation memory in the same application. Every Available pattern has an offline demonstration, xUnit coverage and a standalone guide.

[![C# 14](https://img.shields.io/badge/C%23-14-512BD4)](Directory.Build.props)
[![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)](global.json)
[![Spectre.Console](https://img.shields.io/badge/UI-Spectre.Console-007C91)](src/AIEngineeringPatterns.Console/AIEngineeringPatterns.Console.csproj)
[![xUnit](https://img.shields.io/badge/Tests-xUnit-35495E)](tests/AIEngineeringPatterns.Tests/AIEngineeringPatterns.Tests.csproj)
[![MIT](https://img.shields.io/badge/License-MIT-247A50)](LICENSE)

[Quick start](#quick-start) · [Pattern catalog](#pattern-catalog) · [Console](#spectreconsole) · [Architecture](#architecture-overview) · [Learning path](#learning-path)

## Quick start

Install Git and a .NET 10 SDK in the **10.0.4xx** feature band. The framework-dependent distribution needs the .NET and ASP.NET Core 10 runtimes. [SDK selection](global.json)

```sh
dotnet restore AIEngineeringPatterns.slnx --locked-mode --configfile NuGet.Config -p:NuGetAudit=true -p:NuGetAuditMode=all
dotnet build AIEngineeringPatterns.slnx -c Release --no-restore
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build
```

Use the arrow keys to browse a category, then Enter to open a pattern's guide and run it. Ctrl+C cancels the command. [Getting started](docs/GETTING_STARTED.md)

## Pattern catalog

The catalog contains **73 Available** and **79 Planned** entries across 13 categories. Prompt Chaining and Output Validation also appear in a second category, so the category counts include two shared listings.

| Category | Available | Planned |
| --- | ---: | ---: |
| [LLM Integration](docs/PATTERN_INDEX.md#llm-integration) | 3 | 6 |
| [Prompt Engineering](docs/patterns/prompt-engineering.md) | 10 | 0 |
| [Structured Output](docs/patterns/structured-output.md) | 9 | 0 |
| [Tool Calling](docs/patterns/tool-calling.md) | 12 | 0 |
| [Model Context Protocol](docs/patterns/model-context-protocol.md) | 13 | 0 |
| [Retrieval-Augmented Generation](docs/patterns/retrieval-augmented-generation.md) | 15 | 0 |
| [AI Agents](docs/PATTERN_INDEX.md#ai-agents) | 1 | 11 |
| [Context and Memory](docs/patterns/context-and-memory.md) | 11 | 0 |
| [AI Evaluation and Testing](docs/PATTERN_INDEX.md#ai-evaluation-and-testing) | 0 | 14 |
| [AI Performance and Cost](docs/PATTERN_INDEX.md#ai-performance-and-cost) | 0 | 15 |
| [AI Security and Guardrails](docs/PATTERN_INDEX.md#ai-security-and-guardrails) | 1 | 13 |
| [AI Observability](docs/PATTERN_INDEX.md#ai-observability) | 0 | 10 |
| [Advanced AI Engineering](docs/PATTERN_INDEX.md#advanced-ai-engineering) | 0 | 10 |

The AI Agents category currently links to the shared, fixed Prompt Chaining workflow. AI Evaluation and Testing remains a planned category. The RAG category includes measured retrieval evaluation on the packaged synthetic dataset. [Pattern index](docs/PATTERN_INDEX.md) · [Roadmap](docs/ROADMAP.md)

## Spectre.Console

![Main menu with Browse categories, View pattern catalog, Development status and Exit](docs/assets/screenshots/main-menu.png)

<details>
<summary>Browse categories, choose a pattern and select a provider</summary>

![The AI Engineering category list in Spectre.Console](docs/assets/screenshots/pattern-categories.png)

![The LLM Integration pattern chooser with availability labels](docs/assets/screenshots/pattern-selection.png)

![The live provider choice before any request is authorized](docs/assets/screenshots/provider-selection.png)

</details>

<details>
<summary>Read a guide and inspect execution results</summary>

![Documentation view showing a packaged standalone pattern guide](docs/assets/screenshots/documentation.png)

![Streaming fixture result with latency, chunk count and simulated usage](docs/assets/screenshots/execution-results.png)

</details>

<details>
<summary>Compare Tool Calling, MCP and RAG demonstrations</summary>

![Tool proposals and execution evidence for two synthetic catalog reads](docs/assets/screenshots/tool-calling.png)

![Local MCP capability negotiation with both SDK client profiles](docs/assets/screenshots/mcp.png)

![RAG query, ranked chunks and the cited synthetic answer](docs/assets/screenshots/rag.png)

</details>

Screens show the local application and its fixture evidence. Provider selection stops before a real request.

## CLI usage

Publish the console once, then use the packaged host with each command.

```sh
dotnet publish src/AIEngineeringPatterns.Console -c Release --no-restore -o artifacts/publish/console
dotnet artifacts/publish/console/aipatterns.dll list --category tool-calling --json
dotnet artifacts/publish/console/aipatterns.dll docs prompt-chaining
dotnet artifacts/publish/console/aipatterns.dll run basic-rag
dotnet artifacts/publish/console/aipatterns.dll run --all --json
```

### Offline execution

Offline is the default and needs no API key or installed model. The chat and embedding fixtures are deterministic. Tool Calling uses synthetic inventory, and the MCP SDK communicates with local peers over STDIO or authenticated loopback HTTP. Result timings measure local execution. Reported fixture token counts are simulated. [Offline examples](docs/GETTING_STARTED.md#offline-execution)

### Optional live mode

OpenAI, native Ollama and OpenAI-compatible chat adapters are admitted explicitly through their provider and model profiles. Preview a configuration with `--plan`, which performs admission without sending a model request. The live path checks capabilities, time, request and token limits, and cost reservation when applicable. [Live configuration and examples](docs/GETTING_STARTED.md#live-execution)

## Architecture overview

The Console composes the catalog, pattern registry and execution engine. The Core owns the model port and run policies. Feature lessons reuse the same runtime for LLM orchestration, Prompt Engineering, Structured Output, Tool Calling, Retrieval-Augmented Generation (RAG) and scoped memory.

```mermaid
flowchart LR
    Console["Console and CLI"] --> Core["Core runtime"]
    Console --> Patterns["Patterns and offline fixtures"]
    Console --> Providers["Live providers"]
    Console --> Client["MCP Client"]
    Patterns --> Core
    Providers --> Core
    Client --> Server["MCP Server"]
    Server --> Patterns
```

The arrows follow direct project references. AI Security controls for implemented features include tool allowlisting, scoped approval, local output validation, citation checks and session isolation. [Architecture and contracts](docs/ARCHITECTURE.md) · [Security policy](SECURITY.md)

## Project structure

| Project | Owns |
| --- | --- |
| [Core](src/AIEngineeringPatterns.Core/AIEngineeringPatterns.Core.csproj) | Catalog, registration, chat contracts, admission, execution and tool policy. |
| [Patterns](src/AIEngineeringPatterns.Patterns/AIEngineeringPatterns.Patterns.csproj) | Offline model, lessons, prompt and schema assets, retrieval and memory. |
| [Providers](src/AIEngineeringPatterns.Providers/AIEngineeringPatterns.Providers.csproj) | OpenAI SDK and HTTP adapters with normalized chat responses. |
| [Mcp.Client](src/AIEngineeringPatterns.Mcp.Client/AIEngineeringPatterns.Mcp.Client.csproj) · [Mcp.Server](src/AIEngineeringPatterns.Mcp.Server/AIEngineeringPatterns.Mcp.Server.csproj) | Official Model Context Protocol .NET SDK, local peers and scoped operations. |
| [Console](src/AIEngineeringPatterns.Console/AIEngineeringPatterns.Console.csproj) | Spectre.Console menus, CLI argument handling and results. |
| [Tests](tests/AIEngineeringPatterns.Tests/AIEngineeringPatterns.Tests.csproj) | xUnit suites for handlers, boundaries, provider contracts, terminal entry points and local transports. |

## Learning path

1. Trace the model request contract and streaming events. [Provider Abstraction](docs/patterns/provider-abstraction.md) · [Streaming Responses](docs/patterns/streaming-responses.md)
2. Compare prompt layouts and inspect a rejected result and its repair. [Few-Shot Prompting](docs/patterns/few-shot-prompting.md) · [Invalid Output Recovery](docs/patterns/invalid-output-recovery.md)
3. Follow a tool proposal through host authorization, then make the same kind of read across MCP. [Tool Execution Authorization](docs/patterns/tool-execution-authorization.md) · [MCP Tool Execution](docs/patterns/mcp-tool-execution.md)
4. Ground an answer, compare measured retrieval scores and resume a synthetic conversation across processes. [Citation Grounding](docs/patterns/citation-grounding.md) · [Retrieval Evaluation](docs/patterns/retrieval-evaluation.md) · [Persistent Memory](docs/patterns/persistent-memory.md)

[Learning guide](docs/LEARNING_GUIDE.md) · [Pattern comparison](docs/PATTERN_COMPARISON.md)

## Testing

```sh
dotnet test AIEngineeringPatterns.slnx -c Release --no-build --settings eng/verification.runsettings
```

The CI definition uses Windows and Linux for audited restore, Release build, tests, formatting and published offline runs. Its Linux job also runs Lychee and Gitleaks. [Verification commands](CONTRIBUTING.md#verification) · [CI workflow](.github/workflows/ci.yml)

## Documentation and contributing

[Documentation home](docs/README.md) · [Roadmap](docs/ROADMAP.md) · [Architecture decisions](docs/adr/README.md) · [Contributing](CONTRIBUTING.md)

## License

MIT © BugFactoryX. Adapted DesignPatterns governance and redistributed dependencies retain their respective notices. [MIT License](LICENSE) · [Notices](licenses/THIRD-PARTY-NOTICES.txt) · [BugFactoryX](https://github.com/BugFactoryX)
