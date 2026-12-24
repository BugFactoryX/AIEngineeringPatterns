# MCP Tool Execution

**Available** · `mcp-tool-execution`

## Problem Statement

A model proposal needs the same policy checks when its tool is implemented on another peer.

## Technical Background

The MCP client adapts a remote read into the existing local ToolWorkflow contract.

## Pattern Overview

The console runs the selected lesson against its registered local peer using the official Model Context Protocol .NET SDK. The selected peers are local and the standard run uses no external LLM.

## Architecture Diagram

```mermaid
flowchart LR
    A["McpLessons"] --> B["ToolWorkflow"] --> C["LocalMcpSession"] --> D["SDK tool request"] --> E["LocalMcpContent"]
```

## Implementation Walkthrough

The deterministic model proposes the read. Validate and authorize it locally, call through the SDK, then summarize the validated result.

## Relevant Source Files

- [McpLessons.cs](../../src/AIEngineeringPatterns.Mcp.Client/McpLessons.cs)
- [LocalMcpSession.cs](../../src/AIEngineeringPatterns.Mcp.Client/LocalMcpSession.cs)
- [StdioHost.cs](../../src/AIEngineeringPatterns.Mcp.Server/StdioHost.cs)
- [LocalMcpContent.cs](../../src/AIEngineeringPatterns.Mcp.Server/LocalMcpContent.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **MCP Tool Execution** under **Model Context Protocol** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run mcp-tool-execution --json
```

Use `docs mcp-tool-execution` in the same CLI to read the packaged guide.

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "The local MCP peer reports 12 sellable units of KIT-1042.",
  "tools": {
    "calls": 1,
    "attemptedExecutions": 1,
    "events": [
      {
        "callId": "mcp-catalog-read",
        "toolName": "mcp_lookup_product",
        "arguments": {
          "sku": "KIT-1042"
        },
        "validation": "valid",
        "status": "succeeded",
        "result": {
          "sellable": 12
        },
        "attempts": [
          {
            "number": 1,
            "status": "succeeded"
          }
        ]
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

The shared pipeline preserves its controls across transport choices. The peer adds another failure boundary.

## Security Considerations

Enforce tool and SKU scope on both client and server and validate the result before reuse.

## Performance Considerations

SDK connection and tool latency add to the model-tool-model sequence.

## Common Mistakes

Passing the model proposal straight to the MCP client can bypass local admission.

## When to Use

A registered remote read should participate in a bounded model workflow.

## When Not to Use

The peer or its response shape cannot be qualified for the operation.
