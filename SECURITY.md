# Security policy

Use synthetic data when reporting or exercising an example. The local MCP peers use an isolated child process or a loopback listener with scoped credentials. Live model requests require explicit activation and follow the selected provider's authentication and request limits. Protect credentials, private prompts, and private documentation in issue reports and artifacts.

Use GitHub's private vulnerability reporting feature when it is available. If it is unavailable, contact the repository owner privately before opening a public issue with sensitive details. Describe the affected revision, entry point, observed effect, and a minimal safe reproduction.

The retrieval lessons authorize synthetic documents before parsing or scoring. Only projected numeric facts and scoped citation IDs enter model input. The host validates the returned fact and renders the answer from the same authorized source. [Retrieval boundary](docs/ARCHITECTURE.md#local-retrieval-and-grounding)

The memory demos use fictional owners and synthetic transcripts. The stores scope every operation to an owner and session, apply expiry, and offer explicit session deletion. The host projects validated facts into model input and renders accepted outcomes. [Conversation memory boundary](docs/ARCHITECTURE.md#conversation-memory)

The project CI checks direct and transitive NuGet advisories and scans the configured source scope for secrets. The [verification commands](CONTRIBUTING.md#verification) identify the tools and local checks. The [AI governance rules](docs/ai/engineering-governance.md) define the security boundaries for model providers, tools, local MCP peers, retrieval, and memory.
