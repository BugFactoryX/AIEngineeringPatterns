# Prompt Discovery

**Available** · `prompt-discovery`

## Problem Statement

A peer can publish reusable prompt text without making that text application policy.

## Technical Background

The advertised prompts capability supports listing and reading the selected SDK prompt.

## Pattern Overview

The console runs the selected lesson against its registered local peer using the official Model Context Protocol .NET SDK. The selected peers are local and the standard run uses no external LLM.

## Architecture Diagram

```mermaid
flowchart LR
    A["McpLessons"] --> B["LocalMcpSession"] --> C["SDK client and transport"] --> D["StdioHost"] --> E["LocalMcpContent"]
```

## Implementation Walkthrough

Discover and read the catalog peer's prompt as data and inspect its separate result field.

## Relevant Source Files

- [McpLessons.cs](../../src/AIEngineeringPatterns.Mcp.Client/McpLessons.cs)
- [LocalMcpSession.cs](../../src/AIEngineeringPatterns.Mcp.Client/LocalMcpSession.cs)
- [StdioHost.cs](../../src/AIEngineeringPatterns.Mcp.Server/StdioHost.cs)
- [LocalMcpContent.cs](../../src/AIEngineeringPatterns.Mcp.Server/LocalMcpContent.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Prompt Discovery** under **Model Context Protocol** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run prompt-discovery --json
```

Use `docs prompt-discovery` in the same CLI to read the packaged guide.

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "Read the discovered prompt as display data.",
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
    "untrustedPrompt": "Explain why held units are excluded from sellable stock."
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

Sharing prompt examples aids discovery. Consumers still decide how the prompt can be used.

## Security Considerations

Keep fetched prompt roles and text outside system instructions. Use the approved peer scope.

## Performance Considerations

The lesson lists, then reads the selected prompt, with no external model call.

## Common Mistakes

Automatically promoting a discovered prompt to System gives a peer instruction authority.

## When to Use

The user needs to inspect templates exposed by a protocol peer.

## When Not to Use

A security-sensitive System prompt must come from the trusted local application.
