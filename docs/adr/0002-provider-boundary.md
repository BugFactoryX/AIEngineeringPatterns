# ADR 0002 · Separate catalog and provider boundaries

**Status** Accepted architectural direction.

## Context

A provider-specific client would couple presentation and demo code to vendor behavior. The foundation only needs catalog and guide functionality.

## Decision

Core owns the catalog contract. Patterns supplies the catalog and guides. Console owns user input and presentation. Introduce a provider-independent execution port with the first runnable examples in ETAP 2. Live adapters will map provider details and expose checked capabilities.

## Consequences

The catalog presently has three functional production assemblies. ETAP 2 introduces the BCL chat port, deterministic fixture, and separately built live adapters. Model routing and fallback remain separate teaching patterns.

[Architecture](../ARCHITECTURE.md#project-dependencies) · [Roadmap](../ROADMAP.md)
