# Streamable HTTP Transport

**Available** · `streamable-http-transport`

## Problem Statement

A local MCP server can demonstrate HTTP transport and authentication without an external endpoint.

## Technical Background

LocalMcpHttpHost binds an authenticated SDK endpoint to an ephemeral IPv4 loopback address.

## Pattern Overview

The console runs the selected lesson against its registered local peer using the official Model Context Protocol .NET SDK. The selected peers are local and the standard run uses no external LLM.

## Architecture Diagram

```mermaid
flowchart LR
    A["McpLessons"] --> B["LocalMcpSession"] --> C["SDK client and transport"] --> D["LocalMcpHttpHost"] --> E["LocalMcpContent"]
```

## Implementation Walkthrough

Connect to the loopback host using the SDK client and read the selected peer's stock guide.

## Relevant Source Files

- [McpLessons.cs](../../src/AIEngineeringPatterns.Mcp.Client/McpLessons.cs)
- [LocalMcpSession.cs](../../src/AIEngineeringPatterns.Mcp.Client/LocalMcpSession.cs)
- [LocalMcpHttpHost.cs](../../src/AIEngineeringPatterns.Mcp.Server/LocalMcpHttpHost.cs)
- [LocalMcpContent.cs](../../src/AIEngineeringPatterns.Mcp.Server/LocalMcpContent.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Streamable HTTP Transport** under **Model Context Protocol** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run streamable-http-transport --json
```

Use `docs streamable-http-transport` in the same CLI to read the packaged guide.

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "Read the catalog resource as display data.",
  "value": {
    "connection": {
      "peer": "catalog",
      "transport": "StreamableHttp",
      "negotiatedVersion": "2026-07-28",
      "tools": true,
      "resources": true,
      "prompts": true,
      "statefulSession": false
    },
    "untrustedResource": "Synthetic catalog inventory. Sellable stock excludes held units."
  }
}
```

## Testing

The integration suite runs local SDK clients over both transports. The policy tests cover configured scope, malformed inputs and bounded failures.

```sh
dotnet test AIEngineeringPatterns.slnx -c Release --no-build --filter "FullyQualifiedName~McpIntegrationTests|FullyQualifiedName~McpPolicyTests"
```

[McpIntegrationTests.cs](../../tests/AIEngineeringPatterns.Tests/Mcp/McpIntegrationTests.cs) · [McpPolicyTests.cs](../../tests/AIEngineeringPatterns.Tests/Mcp/McpPolicyTests.cs)

## Advantages and Disadvantages

HTTP makes authentication and endpoint plumbing visible. It introduces lifecycle and credential requirements.

## Security Considerations

Restrict the listener to IPv4 loopback, use scoped ephemeral secrets and do not display them.

## Performance Considerations

Startup, negotiation and HTTP exchange count toward execution time.

## Common Mistakes

Binding the teaching host to all interfaces exposes a synthetic service beyond the demonstration scope.

## When to Use

The transport itself or local authentication needs realistic HTTP evidence.

## When Not to Use

A child process already has a sufficient STDIO channel.
