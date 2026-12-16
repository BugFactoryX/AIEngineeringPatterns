# ADR 0001 · Offline-first execution

**Status** Accepted for the foundation.

## Context

The public teaching project must open its catalog and documentation without credentials or network access after dependency restore. Future model examples need repeatable controls and a way to exercise real services deliberately.

## Decision

The executable loads a versioned offline catalog that presents Available and Planned patterns together. The deterministic provider is the default for runnable chat examples. Live activation requires an explicit provider, model, and approved budget. Local MCP can use a loopback connection without a live model.

## Consequences

CI can validate the application without provider credentials. Live quality and integration will have their own results and evidence.

[AI governance](../ai/engineering-governance.md#execution-and-provider-controls)
