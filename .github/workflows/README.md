# CI quality gates

[CI](ci.yml) runs the .NET gates on Windows and Linux after pushes and on pull requests. The source secret scan and Markdown link check run once on Linux. The checkout token is read-only and credentials are not persisted. Action versions are pinned by commit SHA. Ordinary jobs use public package sources and synthetic fixtures.

| Gate | Evidence |
| --- | --- |
| Source secret scan | Gitleaks uses its standard rules and redacted results. CI verifies the Linux release archive against its pinned SHA-256. |
| Restore and dependency audit | The repository NuGet configuration and lock files control restore. Direct and transitive vulnerabilities and audit sourcing warnings fail the restore step. |
| Release build and test | Builds the pinned SDK feature band with warnings as errors. VSTest rejects a zero-test run using [verification.runsettings](../../eng/verification.runsettings). |
| Format and Markdown | Formatter checks source. The checksum-pinned Lychee CLI checks local Markdown destinations and heading anchors in offline mode. |
| CLI integration | xUnit covers catalog, help, JSON, docs, stdout, stderr, offline execution, and a live preview. The process tests start outside the application output and compare the offline results with the packaged examples in catalog order. |
| Publish and licenses | CI runs all Available demonstrations from the framework-dependent distribution. The xUnit suite checks packaged guides and covers the runtime packages in the dependency notice. |

[Contributing verification](../../CONTRIBUTING.md#verification) gives the equivalent local commands. Hosted branch protection and required status checks are repository settings that need separate evidence. Future live qualification is outside this CI workflow.
