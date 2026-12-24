# Multiple MCP Servers

**Available** · `multiple-mcp-servers`

## Problem Statement

Two peers can advertise similarly named operations with different permissions.

## Technical Background

Each peer owns an SDK client, capability record and qualified tool namespace.

## Pattern Overview

The console runs the selected lesson against its registered local peer using the official Model Context Protocol .NET SDK. The selected peers are local and the standard run uses no external LLM.

## Architecture Diagram

```mermaid
flowchart LR
    A["McpLessons"] --> B["LocalMcpSession per peer"] --> C["SDK peer discovery"]
```

## Implementation Walkthrough

Connect concurrently to the catalog and reference peers. Compare their identities and offers.

## Relevant Source Files

- [McpLessons.cs](../../src/AIEngineeringPatterns.Mcp.Client/McpLessons.cs)
- [LocalMcpSession.cs](../../src/AIEngineeringPatterns.Mcp.Client/LocalMcpSession.cs)
- [StdioHost.cs](../../src/AIEngineeringPatterns.Mcp.Server/StdioHost.cs)
- [LocalMcpContent.cs](../../src/AIEngineeringPatterns.Mcp.Server/LocalMcpContent.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Multiple MCP Servers** under **Model Context Protocol** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run multiple-mcp-servers --json
```

Use `docs multiple-mcp-servers` in the same CLI to read the packaged guide.

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "Both local peers were discovered with independent session ownership.",
  "value": [
    {
      "connection": {
        "peer": "catalog",
        "server": "aipatterns-catalog"
      },
      "tools": [
        {
          "qualifiedId": "catalog/lookup_product"
        }
      ]
    },
    {
      "connection": {
        "peer": "reference",
        "server": "aipatterns-reference"
      },
      "tools": [
        {
          "qualifiedId": "reference/lookup_product"
        }
      ]
    }
  ]
}
```

## Testing

The integration suite runs local SDK clients over both transports. The policy tests cover configured scope, malformed inputs and bounded failures.

```sh
dotnet test AIEngineeringPatterns.slnx -c Release --no-build --filter "FullyQualifiedName~McpIntegrationTests|FullyQualifiedName~McpPolicyTests"
```

[McpIntegrationTests.cs](../../tests/AIEngineeringPatterns.Tests/Mcp/McpIntegrationTests.cs) · [McpPolicyTests.cs](../../tests/AIEngineeringPatterns.Tests/Mcp/McpPolicyTests.cs)

## Advantages and Disadvantages

Independent sessions prevent accidental coupling. Ownership and disposal become more important.

## Security Considerations

Do not share approval, credentials or discovered resource state across peers.

## Performance Considerations

Independent discovery can run concurrently within the run deadline.

## Common Mistakes

Sharing one connection object across peers can misroute an operation.

## When to Use

More than one registered peer contributes local capabilities.

## When Not to Use

One server is sufficient and a second process adds no demonstrated responsibility.
