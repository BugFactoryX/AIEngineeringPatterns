# AI Engineering Patterns

A C# and .NET 10 reference project for learning how to design, test, and evaluate AI-enabled software. The catalog has 152 entries across 13 categories. Seventy-three lessons are runnable offline across LLM Integration, Prompt Engineering, Structured Output, Tool Calling, Model Context Protocol, Retrieval-Augmented Generation, and Context and Memory.

## Quick start

Install a stable .NET 10 SDK in the 10.0.4xx feature band, starting at 10.0.400.

```sh
dotnet restore AIEngineeringPatterns.slnx --locked-mode --configfile NuGet.Config -p:NuGetAudit=true -p:NuGetAuditMode=all
dotnet build AIEngineeringPatterns.slnx -c Release --no-restore
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build
```

Open the CLI without an interactive terminal by supplying a command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- --help
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- --list
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- list --category llm-integration --json
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- docs provider-abstraction
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run --all
```

## Current functionality

- Browse categories, open guides, choose a provider and model, and run Available lessons from Spectre.Console or the CLI.
- Run Provider Abstraction, Model Adapter, and Streaming Responses offline without an account, OpenAI key, or local model. Inspect the response, simulated usage, elapsed time, and streaming first-text time.
- Build and compare prompts, run bounded prompt chains, and validate model JSON with a schema and business rules. [Prompt Engineering lessons](docs/patterns/prompt-engineering.md) · [Structured Output lessons](docs/patterns/structured-output.md)
- Run model-selected catalog tools with schema validation, scoped authorization, bounded execution, and an approval-gated reservation simulation. [Tool Calling lessons](docs/patterns/tool-calling.md)
- Connect to the packaged local MCP server over STDIO or Streamable HTTP, browse its capabilities and catalog, and execute scoped reads. [MCP usage](docs/GETTING_STARTED.md#local-mcp)
- Search synthetic documents with BM25, vector similarity, and rank fusion. Compare the retrieved chunks and assembled context with the cited answer and deterministic evaluation. [Retrieval usage](docs/GETTING_STARTED.md#local-retrieval)
- Run multi-turn conversations, inspect the active context and token budget, search a scoped memory archive, and resume a saved SQLite session after restarting the application. [Context and Memory usage](docs/GETTING_STARTED.md#context-and-memory)
- Preflight or explicitly activate the OpenAI, Ollama, or OpenAI-compatible chat adapter. Adapter contracts are tested with synthetic HTTP, and live qualification applies only to endpoints and models actually exercised. [Live execution](docs/GETTING_STARTED.md#live-execution)

## Planned functionality

The remaining 79 catalog entries retain **Planned** status. [Roadmap](docs/ROADMAP.md) · [AI engineering governance](docs/ai/engineering-governance.md)

[Documentation](docs/README.md) · [Pattern index](docs/PATTERN_INDEX.md) · [Architecture](docs/ARCHITECTURE.md) · [Contributing](CONTRIBUTING.md) · [Security](SECURITY.md)

Project code and documentation are available under the [MIT License](LICENSE). Governance adapted from DesignPatterns retains its [original copyright and permission notice](licenses/DesignPatterns-MIT.txt). The published console ships its [third-party notices](licenses/THIRD-PARTY-NOTICES.txt).
