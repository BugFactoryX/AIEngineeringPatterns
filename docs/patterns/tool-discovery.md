# Tool Discovery

**Available** · `tool-discovery`

## Problem Statement

Identical tool names can appear in more than one MCP peer.

## Technical Background

The client lists tools under a negotiated capability and qualifies each name with its peer.

## Pattern Overview

The console runs the selected lesson against its registered local peer using the official Model Context Protocol .NET SDK. The selected peers are local and the standard run uses no external LLM.

## Architecture Diagram

```mermaid
flowchart LR
    A["McpLessons"] --> B["LocalMcpSession"] --> C["SDK client and transport"] --> D["StdioHost"] --> E["LocalMcpContent"]
```

## Implementation Walkthrough

Discover offers from the selected peer. Inspect the qualified identifier before making an execution decision.

## Relevant Source Files

- [McpLessons.cs](../../src/AIEngineeringPatterns.Mcp.Client/McpLessons.cs)
- [LocalMcpSession.cs](../../src/AIEngineeringPatterns.Mcp.Client/LocalMcpSession.cs)
- [StdioHost.cs](../../src/AIEngineeringPatterns.Mcp.Server/StdioHost.cs)
- [LocalMcpContent.cs](../../src/AIEngineeringPatterns.Mcp.Server/LocalMcpContent.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Tool Discovery** under **Model Context Protocol** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run tool-discovery --json
```

Use `docs tool-discovery` in the same CLI to read the packaged guide.

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "Discovered named tools in the selected peer.",
  "value": {
    "connection": {
      "peer": "catalog",
      "transport": "Stdio",
      "negotiatedVersion": "2025-11-25",
      "tools": true,
      "resources": true,
      "prompts": true,
      "statefulSession": false
    },
    "tools": [
      {
        "qualifiedId": "catalog/lookup_product"
      }
    ]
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

Qualified names avoid collisions. Permission still depends on the client and server operation policy.

## Security Considerations

Treat returned tool metadata as data and authorize execution separately.

## Performance Considerations

One list exchange is enough to observe this peer's tool offer.

## Common Mistakes

Persisting a bare tool name loses its peer and security context.

## When to Use

Clients dynamically inspect an approved peer's callable capabilities.

## When Not to Use

A fixed method is already selected and discovery adds no value.
