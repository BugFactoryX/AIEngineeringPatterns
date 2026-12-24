# Contributing

Choose the smallest change that preserves the teaching and application contracts. Read [AGENTS.md](AGENTS.md) and the applicable local scopes. Record the approved ETAP, affected paths, evidence, and reviewer in the pull request. Only approved example runners may change a catalog entry's availability.

## Verification

Run the following commands from the repository root. Restore uses the configured NuGet sources. The xUnit unit and integration tests use local packages and synthetic inputs.

```sh
dotnet restore AIEngineeringPatterns.slnx --locked-mode --force-evaluate --configfile NuGet.Config -p:NuGetAudit=true -p:NuGetAuditMode=all -p:NuGetAuditLevel=low -p:TreatWarningsAsErrors=true
dotnet build AIEngineeringPatterns.slnx -c Release --no-restore -p:TreatWarningsAsErrors=true
dotnet test AIEngineeringPatterns.slnx -c Release --no-build --settings eng/verification.runsettings
dotnet format AIEngineeringPatterns.slnx --no-restore --verify-no-changes
dotnet publish src/AIEngineeringPatterns.Console -c Release --no-restore -o artifacts/publish/console
dotnet artifacts/publish/console/aipatterns.dll run --all
git diff --check
```

Use Lychee 0.24.2 for local Markdown links and Gitleaks 8.30.0 for source scanning. Run the same commands as [CI](.github/workflows/ci.yml) with the tools on PATH.

```sh
lychee --offline --include-fragments=anchor-only '*.md' '.github/**/*.md' 'docs/**/*.md' 'eng/**/*.md' 'src/**/AGENTS.md' 'tests/**/AGENTS.md'
gitleaks dir --config .gitleaks.toml --redact=100 --no-banner .
```

Record what ran, including platform, SDK, failures, and NOT VERIFIED checks. For an interactive change, exercise the relevant xUnit menu test. For a structural change, run the project boundary test and review the architecture diagram. A new Available lesson must pass the packaged guide test. For a package change, check the redistributed dependencies and their notices. The xUnit run settings reject an empty suite.

An independent reviewer checks the final implementation state against the [repository rules](docs/engineering-guidelines.md#verification-and-review). A technically green check provides evidence for the scope of that check. The owner approves stage closure after the independent review.

[Workflow](.github/workflows/README.md) · [Migration](docs/GOVERNANCE_MIGRATION.md)
