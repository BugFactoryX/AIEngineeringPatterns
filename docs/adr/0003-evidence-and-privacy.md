# ADR 0003 · Verification evidence and data privacy

**Status** Accepted for the foundation.

## Context

Synthetic fixture tests, protocol tests, and live model trials support different learning claims. A published report should be traceable while protecting user data.

## Decision

Record the executable, SDK, platform, mode, corpus or fixture revision, and actual results when available. Run deterministic project gates in ordinary CI. Use explicit qualification runs and protected configuration for future live results. Export only approved metadata and synthetic case identifiers by default.

## Consequences

An offline PR result verifies the implemented deterministic path. Live adapter availability describes an explicitly admitted integration path. Quality comparisons require a separately qualified provider, model, corpus and measurement record.

[Qualification](../ai/qualification.md) · [Security](../../SECURITY.md)
