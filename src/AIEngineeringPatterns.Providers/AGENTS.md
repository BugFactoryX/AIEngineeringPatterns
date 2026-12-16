# Provider instructions

Apply the [root instructions](../../AGENTS.md) and [AI engineering governance](../../docs/ai/engineering-governance.md). This project owns SDK and HTTP transport, provider wire contracts, and credential acquisition. Only explicitly admitted live runs resolve an adapter. Keep vendor payloads and exception bodies inside the adapter. Use the fixed OpenAI endpoint with its own key, keep the compatible and Ollama secrets distinct, and exercise transport, failure, cancellation, and streaming contracts with synthetic HTTP fixtures.
