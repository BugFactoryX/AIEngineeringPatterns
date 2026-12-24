# MCP Client

**Available** · `mcp-client`

## Problem Statement

A client must establish peer identity and capability before it uses remote content.

## Technical Background

LocalMcpSession wraps a peer-specific SDK client and checks the selected protocol profile.

## Pattern Overview

The console runs the selected lesson against its registered local peer using the official Model Context Protocol .NET SDK. The selected peers are local and the standard run uses no external LLM.

## Architecture Diagram

```mermaid
flowchart LR
    A["McpLessons"] --> B["LocalMcpSession"] --> C["SDK client and transport"] --> D["StdioHost"] --> E["LocalMcpContent"]
```

## Implementation Walkthrough

Connect to the approved peer, verify identity and capability, read the tool offer and dispose the connection.

## Relevant Source Files

- [McpLessons.cs](../../src/AIEngineeringPatterns.Mcp.Client/McpLessons.cs)
- [LocalMcpSession.cs](../../src/AIEngineeringPatterns.Mcp.Client/LocalMcpSession.cs)
- [StdioHost.cs](../../src/AIEngineeringPatterns.Mcp.Server/StdioHost.cs)
- [LocalMcpContent.cs](../../src/AIEngineeringPatterns.Mcp.Server/LocalMcpContent.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **MCP Client** under **Model Context Protocol** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run mcp-client --json
```

Choose a transport, peer, and compatible revision as documented under [Local MCP](../GETTING_STARTED.md#local-mcp).

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "The SDK client connected, read the offer, and closed the session.",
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
    "closed": true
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

An SDK client owns the lifecycle. The application still needs an endpoint and capability policy.

## Security Considerations

Bind the observed peer to the registered selection. Treat discovered descriptions and content as untrusted.

## Performance Considerations

Connection setup and teardown are included in the observed lesson duration.

## Common Mistakes

Reusing a session with another peer or principal can mix permission and correlation state.

## When to Use

A tool host needs to browse a registered standard protocol peer.

## When Not to Use

The endpoint or required protocol profile has not been approved.
