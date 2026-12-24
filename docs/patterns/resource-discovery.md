# Resource Discovery

**Available** · `resource-discovery`

## Problem Statement

Inventory help needs to be selectable without granting permission to call a tool.

## Technical Background

An SDK resource offer advertises a URI and metadata and supports a separate read.

## Pattern Overview

The console runs the selected lesson against its registered local peer using the official Model Context Protocol .NET SDK. The selected peers are local and the standard run uses no external LLM.

## Architecture Diagram

```mermaid
flowchart LR
    A["McpLessons"] --> B["LocalMcpSession"] --> C["SDK client and transport"] --> D["StdioHost"] --> E["LocalMcpContent"]
```

## Implementation Walkthrough

List resources and read the selected stock guide. Display the untrusted record in its own result field.

## Relevant Source Files

- [McpLessons.cs](../../src/AIEngineeringPatterns.Mcp.Client/McpLessons.cs)
- [LocalMcpSession.cs](../../src/AIEngineeringPatterns.Mcp.Client/LocalMcpSession.cs)
- [StdioHost.cs](../../src/AIEngineeringPatterns.Mcp.Server/StdioHost.cs)
- [LocalMcpContent.cs](../../src/AIEngineeringPatterns.Mcp.Server/LocalMcpContent.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Resource Discovery** under **Model Context Protocol** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run resource-discovery --json
```

Use `docs resource-discovery` in the same CLI to read the packaged guide.

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "Read the catalog resource as display data.",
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

Discovery separates browsing from execution. URI validation and origin tracking are still necessary.

## Security Considerations

Accept only the registered peer's resource and treat its contents as display data.

## Performance Considerations

Listing and reading are separate bounded protocol operations.

## Common Mistakes

Treating resource text as instructions grants it control over a future model request.

## When to Use

A protocol peer exposes a bounded read-only document.

## When Not to Use

An arbitrary resource URI would be dereferenced outside the approved peer.
