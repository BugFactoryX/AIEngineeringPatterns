# MCP Authentication and Authorization

**Available** · `mcp-authentication-and-authorization`

## Problem Statement

Knowing a caller's identity does not establish permission to execute an offered operation.

## Technical Background

The HTTP server maps scoped bearer credentials to separate browse and execution policy.

## Pattern Overview

The console runs the selected lesson against its registered local peer using the official Model Context Protocol .NET SDK. The selected peers are local and the standard run uses no external LLM.

## Architecture Diagram

```mermaid
flowchart LR
    A["McpLessons"] --> B["LocalMcpSession"] --> C["SDK client and transport"] --> D["LocalMcpHttpHost"] --> E["LocalMcpContent"]
```

## Implementation Walkthrough

Observe a challenge without credentials, browse using the low-privilege token and observe the server deny execution to that identity.

## Relevant Source Files

- [McpLessons.cs](../../src/AIEngineeringPatterns.Mcp.Client/McpLessons.cs)
- [LocalMcpSession.cs](../../src/AIEngineeringPatterns.Mcp.Client/LocalMcpSession.cs)
- [LocalMcpHttpHost.cs](../../src/AIEngineeringPatterns.Mcp.Server/LocalMcpHttpHost.cs)
- [LocalBearerAuthentication.cs](../../src/AIEngineeringPatterns.Mcp.Server/LocalBearerAuthentication.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **MCP Authentication and Authorization** under **Model Context Protocol** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run mcp-authentication-and-authorization --json
```

Use `docs mcp-authentication-and-authorization` in the same CLI to read the packaged guide.

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "The peer authenticated discovery and denied execution to the browse identity.",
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
    "status": 401,
    "serverDeniedExecution": true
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

Distinct scopes make browse useful without authorizing a call. Credentials still need lifecycle controls.

## Security Considerations

Generate ephemeral secrets for IPv4 loopback and avoid logging them or propagating them to model inputs.

## Performance Considerations

The lesson exercises separate authentication and authorization round trips.

## Common Mistakes

Giving every authenticated request the execution scope erases least privilege.

## When to Use

An HTTP MCP host serves callers with separate discovery and execution roles.

## When Not to Use

A pure in-process example needs no network authentication boundary.
