# Test instructions

Apply the [root instructions](../../AGENTS.md). Mirror the application features and centralize imports in this project's [GlobalUsings.cs](GlobalUsings.cs). Use behavior-oriented test names, readable arrange/act/assert, deterministic synthetic inputs, and explicit failure expectations. Use `CancellationToken.None` for fixture-only commands with no cancellable external dependency. The menu test owns its bounded deadline. Preserve the approved catalog fixture as a separate review surface when changing catalog metadata.
