# MCP Permission Boundaries

**Available** · `mcp-permission-boundaries`

## Problem Statement

A browse session should not inherit the power to execute the tool it discovers.

## Technical Background

The permission lesson uses a distinct approved operation and a separately scoped execution identity.

## Pattern Overview

The console runs the selected lesson against its registered local peer using the official Model Context Protocol .NET SDK. The selected peers are local and the standard run uses no external LLM.

## Architecture Diagram

```mermaid
flowchart LR
    A["McpLessons"] --> B["LocalMcpSession"] --> C["SDK client and transport"] --> D["LocalMcpHttpHost"] --> E["LocalMcpContent"]
```

## Implementation Walkthrough

Discover tools using browse scope. In the console or CLI approve the exact qualified catalog read to take the separate execution path.

## Relevant Source Files

- [McpLessons.cs](../../src/AIEngineeringPatterns.Mcp.Client/McpLessons.cs)
- [LocalMcpSession.cs](../../src/AIEngineeringPatterns.Mcp.Client/LocalMcpSession.cs)
- [LocalMcpHttpHost.cs](../../src/AIEngineeringPatterns.Mcp.Server/LocalMcpHttpHost.cs)
- [LocalMcpContent.cs](../../src/AIEngineeringPatterns.Mcp.Server/LocalMcpContent.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **MCP Permission Boundaries** under **Model Context Protocol** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run mcp-permission-boundaries --json
```

The default command only browses. Add `--approve-tool catalog/lookup_product:KIT-1042` to approve that operation.

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "Discovery completed. The separate tool operation requires approval.",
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
    "approved": false,
    "executions": 0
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

Separate scopes make approval observable. Execution needs an additional connection or credential context.

## Security Considerations

Keep the default denied state and bind approval to the peer, tool and SKU.

## Performance Considerations

The default run only browses. An approved read adds its distinct exchange.

## Common Mistakes

Elevating the existing browse session or reusing an approval across peers can mix privilege.

## When to Use

Discovery and invocation should have different authorization scopes.

## When Not to Use

The allowed operation has no useful browse phase separate from its application call.
