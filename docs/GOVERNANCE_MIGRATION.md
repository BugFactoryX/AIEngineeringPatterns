# Governance migration

The foundation was approved for STRICT implementation. The references were reviewed read-only at [DesignPatterns `453f3fe3e9592ef85992271b3ae3cade6e3dd200`](https://github.com/BugFactoryX/DesignPatterns/tree/453f3fe3e9592ef85992271b3ae3cade6e3dd200) and [AICore `c7b5f46e0e2f6cccfb1c336a805fa96c0395cc28`](https://github.com/BugFactoryX/AICore/tree/c7b5f46e0e2f6cccfb1c336a805fa96c0395cc28). The target license was approved as MIT with BugFactoryX as the named copyright holder. Material adapted from DesignPatterns retains the [original MIT copyright and permission notice](../licenses/DesignPatterns-MIT.txt). The AICore source tree served as a conceptual reference for AI rules.

## Rule-by-rule disposition

The foundation retained all 94 rule IDs from the pinned DesignPatterns [guidelines](engineering-guidelines.md). At migration, the eight rule bodies below were adapted and the other rule bodies retained. Use the canonical guidelines for the current text.

| Rule | Adaptation and reason |
| --- | --- |
| GOV-001 | Uses the approved project architecture rather than treating a single console assembly as the total architecture. Compliance still begins at the first implementation step. |
| USING-003 | Replaces the namespace prefix used in ordering examples with AIEngineeringPatterns. The project still owns its explicit imports. |
| TYPE-005 | Places all English user-facing messages with presentation, consistent with CLI and menu behavior. Typed errors remain separate. |
| ARCH-001 | Records Core, Patterns, Console, and test ownership. The original independent examples, explicit composition, and rendering boundary remain. |
| ARCH-002 | Transfers registry ownership to PatternCatalog and identifies the embedded data and packaged guide owners. |
| CONFIG-002 | Adds CPM, approved NuGet source and lock ownership. Project files still own their references and resource declarations. |
| TEST-001 | Routes to the target xUnit project's scoped instructions. Deterministic cases and relevant failures remain required. |
| TEST-003 | Separates runner or catalog, CLI/menu, build/publish guide, and future live evidence by the claim being verified. |

The non-numbered changes update the canonical title and solution/test links, route AI-specific rules to one owner, and add independent review and owner approval at each implementation-stage boundary. No original rule ID was discarded. [Pinned reference rules](https://github.com/BugFactoryX/DesignPatterns/blob/453f3fe3e9592ef85992271b3ae3cade6e3dd200/docs/engineering-guidelines.md)

## File and control disposition

| Reference area | Target disposition |
| --- | --- |
| `.editorconfig` and Claude import | Preserved. The target uses the same canonical import and [original EditorConfig](../.editorconfig). |
| Root, console, pattern, and test `AGENTS.md` and Copilot adapter | Adapted to the target projects and [root routing](../AGENTS.md). Additional Core, automation, and verification scopes match new boundaries. Exact-path approval, review, Git scope, and STOP rules are retained. |
| Build, CI, SDK, and packaging | Shared properties retain .NET 10, nullable analysis, and explicit usings. The target adds C# 14, CPM, lock files, audited restore, VSTest empty-run protection, Windows/Linux CI, Lychee local link validation, source secret scanning, xUnit CLI integration tests, and an offline run from the published distribution. The SDK pin accepts patches only in the 10.0.4xx feature band, allowing the installed Windows and Linux SDKs to exercise one feature band. |
| Git ignore, line endings, and artifacts | Retains the shared output/IDE patterns, adds local credential patterns and LF Git attributes, and uses an ignored work area for publish output and the scanner. |
| Lesson hierarchy and public navigation | Reuses the source organization without taking its lessons, structural pattern examples, screenshots, or fixture data. Planned catalog entries use shared category notes until they have executable examples. The repository now has a standalone guide for every Available ID, with category-level entry points and separate learning and comparison pages. |
| DesignPatterns historical migration | Its IACore archive and project-specific evidence remain historical reference material. This document maps the actual pinned DesignPatterns rules and checked-in target controls. |
| AICore AI rules | [Target AI governance](ai/engineering-governance.md) expresses independent rules for provider clients, prompts, tools, MCP, evaluation, privacy and budgets. AICore's product catalog rules, named models, Secret/Session paths, and host configuration are outside the target scope. |
| Branch and review enforcement | Repository Markdown defines the process. The workflow defines enforceable job failures when hosted. Classic DesignPatterns branch-protection details were inaccessible during planning. The target repository hosted status and independent review remain separate evidence. |

The console verifies catalog, help, and documentation through xUnit integration tests. **Prompt Chaining** and **Output Validation** each have one stable ID with two category assignments, for 152 unique entries from 154 catalog mentions.

## Research adaptation

The three supplied governance research reports informed progressive disclosure, risk-based review, and a distinction between rules, workflow and controls. The root file routes work and states invariants. Scoped files describe the differences that matter inside their directories. The two canonical guidelines own durable rules, and the existing .NET, xUnit, and workflow checks enforce the subsets they measure. Independent review and owner decisions remain part of the workflow.

[Architecture](ARCHITECTURE.md) · [Roadmap](ROADMAP.md) · [CI controls](../.github/workflows/README.md)
