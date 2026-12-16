# Model Context Protocol lessons

## MCP Server

Start the local inventory server and inspect what it publishes through the official SDK. The catalog peer offers a read tool, a resource, and a prompt.

## MCP Client

Connect to an approved peer, verify its identity and negotiated version, read the tool offer, then close the connection.

## STDIO Transport

The client starts the packaged server as a child process with a minimal environment and owns shutdown. The SDK handles protocol messages over the child's standard input and output.

## Streamable HTTP Transport

Connect to an authenticated IPv4 loopback endpoint. The SDK serves discovery-based requests and initialize-based sessions on the same endpoint.

## Tool Discovery

List tools from a selected server. Their qualified identifiers include the registered peer name so identical tool names stay distinct.

## Resource Discovery

List resources and read the selected peer's stock guide. The client treats its contents as display data within the local resource boundary.

## Prompt Discovery

List and read a prompt from the catalog peer. Its text is displayed as data under the server's advertised prompt capability.

## MCP Tool Execution

The deterministic model proposes the read tool. The existing tool runtime validates and authorizes it, then the SDK client executes it on the local server. The model summarizes the validated result.

## MCP Capability Negotiation

Connect a 2025-11-25 initialize client and a 2026-07-28 discovery client to the same loopback endpoint and inspect their capabilities and session modes.

## Multiple MCP Servers

Connect to the catalog and reference peers concurrently. Each connection owns its session and tool namespace.

## MCP Authentication and Authorization

An unauthenticated HTTP request gets a challenge. The browse credential can discover tools, and the server denies its attempt to execute a tool.

## MCP Error Handling

Send a known numeric SKU fixture to the local server. Observe its MCP parameter error as a typed application outcome.

## MCP Permission Boundaries

Discovery leaves the client in a browse-only scope. The menu can ask for approval of a separate read operation. The CLI accepts `--approve-tool catalog/lookup_product:KIT-1042` for the catalog peer.
