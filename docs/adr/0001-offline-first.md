# ADR 0001 · Offline-first execution

**Status** Accepted for the foundation.

## Context

The public teaching project must open its catalog and documentation without credentials or network access after dependency restore. Future model examples need repeatable controls and a way to exercise real services deliberately.

## Decision

The initial executable loads a versioned offline catalog. Implemented functionality and planned entries are visible through the same catalog. In future stages, a deterministic fixture provider will be the default for runnable examples. Explicit live activation will select a qualified provider, model, and budget.

## Consequences

CI can validate the application without provider credentials. Live quality and integration will have their own results and evidence.

[AI governance](../ai/engineering-governance.md#execution-and-provider-controls)
