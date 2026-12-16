# Agent compatibility

The [root AGENTS.md](../AGENTS.md) is the common entry point. Precedence and hand-opened local scopes apply regardless of the client discovery order. The repository has an adapter for Claude Code and GitHub Copilot. It has no client-specific copy of the canonical rules.

| Client | Entry point or verification |
| --- | --- |
| Codex | Start at the repository root, confirm the applicable root and local scopes, and explicitly open descendant scopes for a cross-project change. |
| Claude Code | [CLAUDE.md](../CLAUDE.md) imports root AGENTS. Inspect the active memory and open relevant local scopes when needed. |
| GitHub Copilot | The [repository adapter](../.github/copilot-instructions.md) points to the common rules. Inspect scope support for the actual IDE or hosted review surface. |
| Cursor, Pi, and Cline | Supply root and relevant local AGENTS when automatic discovery is incomplete. Check the loaded instructions on the active client. |
| Gemini CLI and Qwen Code | Supply the common files to the configured native entry point or context. Keep any future repository adapter as a pointer. |

To verify a client, record its version, working directory, expected and loaded instruction files, and whether loading was automatic or manual. Exercise a review spanning Core, Console, and tests, then verify the instructions for all three scopes were present. The checked-in adapters and paths can be statically checked. Record live client and hosted review loading separately for each surface exercised. Always open the applicable local scopes when automatic discovery is incomplete.

[Reference client matrix](https://github.com/BugFactoryX/DesignPatterns/blob/453f3fe3e9592ef85992271b3ae3cade6e3dd200/docs/AGENT_COMPATIBILITY.md) · [Verification](engineering-guidelines.md#verification-and-review)
