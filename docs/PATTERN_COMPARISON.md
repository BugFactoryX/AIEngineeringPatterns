# Pattern comparison

Use these pairs when two lessons solve adjacent problems. Every row points to an Available implementation.

| Decision | Patterns to compare | What to observe |
| --- | --- | --- |
| Reuse one input shape or assemble policies | [Prompt Template](patterns/prompt-template.md) · [Prompt Composition](patterns/prompt-composition.md) | Named value slots versus reusable instruction blocks and separate ticket data. |
| Receive incremental text or a checked object | [Streaming Responses](patterns/streaming-responses.md) · [Typed Structured Output](patterns/typed-structured-output.md) | Terminal stream validity and first-text timing versus whole-object validation and mapping. |
| Validate structure or evaluate domain meaning | [JSON Schema Validation](patterns/json-schema-validation.md) · [Deterministic Business Validation](patterns/deterministic-business-validation.md) | Required properties and types versus category, urgency, and order coherence. |
| Execute dependent or independent operations | [Sequential Tool Calling](patterns/sequential-tool-calling.md) · [Parallel Tool Calling](patterns/parallel-tool-calling.md) | Scope derived from a previous result versus a bounded batch of independent reads. |
| Offer a capability or approve its use | [Dynamic Tool Discovery](patterns/dynamic-tool-discovery.md) · [Human Approval Before Tool Execution](patterns/human-approval-before-tool-execution.md) | Available definitions versus authority for one specific proposed simulation. |
| Own a peer process or an HTTP endpoint | [STDIO Transport](patterns/stdio-transport.md) · [Streamable HTTP Transport](patterns/streamable-http-transport.md) | Child process ownership versus authenticated loopback exchanges and capability negotiation. |
| Score exact terms, concepts or both | [Keyword Search](patterns/keyword-search.md) · [Vector Search](patterns/vector-search.md) · [Hybrid Search](patterns/hybrid-search.md) | BM25, positive cosine similarity, and rank positions joined by reciprocal rank fusion. |
| Supply supporting evidence or validate a returned reference | [Context Assembly](patterns/context-assembly.md) · [Citation Grounding](patterns/citation-grounding.md) | Bounded authorized input facts versus a returned citation and value checked against that exact context. |
| Keep recent turns or recover older facts | [Sliding Window](patterns/sliding-window.md) · [Memory Retrieval](patterns/memory-retrieval.md) | A recent-turn boundary versus BM25 scores for older observations in the same session. |
| Store a session for one process or across restarts | [Session-Based Memory](patterns/session-based-memory.md) · [Persistent Memory](patterns/persistent-memory.md) | In-memory session lifetime versus SQLite commit, replay, retention and deletion. |

[Learning guide](LEARNING_GUIDE.md) · [Full catalog](PATTERN_INDEX.md)
