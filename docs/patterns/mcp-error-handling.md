# MCP Error Handling

**Available** · `mcp-error-handling`

## Problem Statement

A protocol error must be distinguishable from a successful tool outcome or transport loss.

## Technical Background

LocalMcpSession maps bounded SDK failures into typed application diagnostics.

## Pattern Overview

The console runs the selected lesson against its registered local peer using the official Model Context Protocol .NET SDK. The selected peers are local and the standard run uses no external LLM.

## Architecture Diagram

```mermaid
flowchart LR
    A["McpLessons"] --> B["LocalMcpSession"] --> C["SDK client and transport"] --> D["StdioHost"] --> E["LocalMcpContent"]
```

## Implementation Walkthrough

Send the known invalid numeric SKU fixture and inspect the server's MCP parameter error as an application result.

## Relevant Source Files

- [McpLessons.cs](../../src/AIEngineeringPatterns.Mcp.Client/McpLessons.cs)
- [LocalMcpSession.cs](../../src/AIEngineeringPatterns.Mcp.Client/LocalMcpSession.cs)
- [StdioHost.cs](../../src/AIEngineeringPatterns.Mcp.Server/StdioHost.cs)
- [LocalMcpContent.cs](../../src/AIEngineeringPatterns.Mcp.Server/LocalMcpContent.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **MCP Error Handling** under **Model Context Protocol** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run mcp-error-handling --json
```

Use `docs mcp-error-handling` in the same CLI to read the packaged guide.

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "The local peer rejected a numeric SKU with an MCP parameter error.",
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
    "diagnostic": "InvalidToolArguments",
    "dispatched": false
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

A typed result helps the caller apply a safe policy. Some protocol-specific details are intentionally bounded.

## Security Considerations

Never display credentials or raw transport internals with the diagnostic.

## Performance Considerations

The operation fails before successful tool dispatch. Automatic retry is inappropriate for this input.

## Common Mistakes

Classifying invalid arguments as transient can turn a deterministic failure into repeated traffic.

## When to Use

Clients need to handle validation, cancellation or transport loss differently.

## When Not to Use

An internal checked call cannot encounter an external protocol boundary.
