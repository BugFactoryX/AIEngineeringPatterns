# MCP Capability Negotiation

**Available** · `mcp-capability-negotiation`

## Problem Statement

Clients with different protocol profiles need a verified view of the same peer.

## Technical Background

The SDK supports the 2025-11-25 initialize flow and a 2026-07-28 discovery flow for this lesson.

## Pattern Overview

The console runs the selected lesson against its registered local peer using the official Model Context Protocol .NET SDK. The selected peers are local and the standard run uses no external LLM.

## Architecture Diagram

```mermaid
flowchart LR
    A["McpLessons"] --> B["LocalMcpSession"] --> C["SDK client and transport"] --> D["LocalMcpHttpHost"] --> E["LocalMcpContent"]
```

## Implementation Walkthrough

Connect both configured clients to the same loopback server and compare capabilities and session modes.

## Relevant Source Files

- [McpLessons.cs](../../src/AIEngineeringPatterns.Mcp.Client/McpLessons.cs)
- [LocalMcpSession.cs](../../src/AIEngineeringPatterns.Mcp.Client/LocalMcpSession.cs)
- [LocalMcpHttpHost.cs](../../src/AIEngineeringPatterns.Mcp.Server/LocalMcpHttpHost.cs)
- [LocalMcpContent.cs](../../src/AIEngineeringPatterns.Mcp.Server/LocalMcpContent.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **MCP Capability Negotiation** under **Model Context Protocol** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run mcp-capability-negotiation --json
```

Compare the default run with the supported flags under [Local MCP](../GETTING_STARTED.md#local-mcp).

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "Both SDK clients discovered tools on the same loopback server.",
  "value": {
    "initialize": {
      "negotiatedVersion": "2025-11-25",
      "statefulSession": true,
      "tools": true
    },
    "discover": {
      "negotiatedVersion": "2026-07-28",
      "statefulSession": false,
      "tools": true
    },
    "toolsPerClient": [
      1,
      1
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

Negotiation keeps version expectations explicit. Each supported profile needs coverage.

## Security Considerations

Reject unexpected identity or protocol data and check operation capabilities after connection.

## Performance Considerations

Two local clients make independent exchanges against one endpoint.

## Common Mistakes

Assuming an advertised tool list implies compatible session semantics can break lifecycle handling.

## When to Use

A teaching example or integration must qualify several supported SDK protocol flows.

## When Not to Use

There is only one supported profile and no comparison requirement.
