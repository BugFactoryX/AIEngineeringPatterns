# AI qualification

xUnit verifies the catalog, menu and CLI commands, and deterministic demonstrations. The CLI process test checks catalog order and compares every offline result with the JSON excerpt in its packaged guide. Synthetic HTTP responses cover the text, streaming, JSON, schema, and tool-call contracts of the live adapters. Prompt workflows use fixed expected results, and output validation distinguishes parse, schema, and business failures. Tool fixtures exercise scoped dispatch, cancellation, timeout, parallel execution, deduplication, and approvals with no external effects. Actual model endpoint behavior requires an approved live run. The local MCP integration tests exercise the packaged child server and loopback endpoint directly. [CLI process tests](../../tests/AIEngineeringPatterns.Tests/Console/CliProcessTests.cs) · [SDK and protocol matrix](../ARCHITECTURE.md#local-mcp-integration)

## Evidence classes

| Evidence | Claim |
| --- | --- |
| Deterministic fixture | Known input, application behavior, and specific expected outcome. |
| Protocol integration | Actual peer, transport, version and capabilities for the tested operation. |
| Live qualification | Actual endpoint, provider, selected model and profile, request limits, measurement and model outcome. |

## Run manifest

Capture the run ID, mode, UTC timestamp, Git revision and dirty state, platform and SDK, provider and model ID and revision when known, effective prompt and schemas, dataset and evaluator fingerprint, runtime settings and limits, repetitions, warmup, sample count, token usage and its source. Use safe, allowlisted metadata. Record unsupported, unverified, interrupted, and uncertain outcomes explicitly.

The future live profile must define case selection and acceptance before spending budget. Compare candidates with the same cases and scoped settings. Use deterministic business assertions and human evaluation where needed. Report planned and scored cases, uncertainty, and the boundaries of each claim.

The retrieval evaluator records a corpus fingerprint, indexed ranking profile, fixture embedding revision, and relevance dataset fingerprint. Precision and Recall count unique documents over the full chunk ranking. Precision divides by the number of returned documents and Recall divides by the number of labeled relevant documents. Precision@3 and Recall@3 count unique relevant documents only within the first three chunk slots used for context assembly. Precision@3 divides by three. Missing denominators produce null and are omitted from the corresponding macro average. Mean Reciprocal Rank uses the first relevant chunk position for each answerable query and scores a miss as zero. Metadata accuracy compares exact indexed document sets. Citation correctness is the proportion of fixed expected gate outcomes the validator matches. [Retrieval lessons](../patterns/retrieval-augmented-generation.md) · [NIST evaluation measures](https://trec.nist.gov/pubs/trec16/appendices/measures.pdf)

[AI rules](engineering-governance.md#evaluation-privacy-and-observability) · [Foundation checks](../../CONTRIBUTING.md#verification)

The context and memory tests compare the budget estimates with captured model requests and check that windowing and pruning preserve the transcript. The SQLite integration tests use separate application processes to verify restart recovery, duplicate dispatch protection, interrupted turns, and deletion. The evaluator's vector fixture measures deterministic retrieval over the authorized session. [Context and Memory lessons](../patterns/context-and-memory.md)
