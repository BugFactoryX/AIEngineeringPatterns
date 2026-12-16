# ADR 0002 · Separate catalog and provider boundaries

**Status** Accepted architectural direction.

## Context

A provider-specific client would couple presentation and demo code to vendor behavior. The foundation only needs catalog and guide functionality.

## Decision

Core owns the catalog contract and provider-independent execution port. Patterns supplies the catalog, guides, scenario assets, and offline fixtures. Console owns user input, composition, and presentation. Live adapters map provider-specific details and expose capabilities checked at admission.

## Consequences

The initial catalog spanned Core, Patterns and Console. ETAP 2 shipped the chat port, deterministic fixture and provider adapters. Local MCP uses separate SDK-backed client and server projects. Model routing and fallback remain Planned.

[Architecture](../ARCHITECTURE.md#project-dependencies) · [Roadmap](../ROADMAP.md)
