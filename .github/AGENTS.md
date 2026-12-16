# Automation instructions

Apply the [root instructions](../AGENTS.md). Use read-only workflow permissions, full commit SHA Action pins, locked NuGet restore, the xUnit verification suite, and offline execution of the published console. Keep required pull-request jobs credential-free. Consult [workflow controls](workflows/README.md) before changing matrix jobs, gate semantics, or deployment behavior.
