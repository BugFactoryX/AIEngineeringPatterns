# Context and Memory lessons

## Conversation History

Read the ordered transcript and watch two fixture requests append complete turns. Choose **Run and show the conversation history** in the menu or use `--show-history` to see the original messages.

## Sliding Window

Compare the transcript with the last two completed turns considered for the next context. The lesson keeps the full history and reports the turn numbers admitted by the window.

## Context Window Management

Inspect the configured context window, reserved output, and available input. The assembler fits whole facts into the remaining window and the runtime checks the actual prompt before dispatch.

## Token Budget Management

Run the bounded input profile and compare the conservative token estimates before and after context assembly. The lesson counts omitted facts and reports simulated usage from the fixture separately.

## Conversation Summarization

Inspect the compact summary built from typed facts in earlier turns. The final request recalls a stock fact from that summary. The transcript retains all of its original turns.

## Session-Based Memory

Follow a short conversation across two requests and reopen the same in-process session. The menu also supports saving and resuming a named in-memory session within the same application process.

## Persistent Memory

The default demonstration reopens a temporary SQLite store between its two requests. Use the save and resume actions in separate CLI invocations to observe recovery across application processes. A completed action replays its committed result on retry. An interrupted reservation reports an uncertain outcome. [Local session commands](../GETTING_STARTED.md#context-and-memory)

## Semantic Memory

Search an archive for “Quay supply” with the ETAP 6 concept embedding and vector store. Inspect cosine scores and the earlier turn selected from the current session. This uses a deterministic vocabulary fixture.

## User Context Isolation

Create two fictional owners with the same session ID and a fresh session for the active owner. The run verifies that the foreign scope starts empty and that a write to it leaves the active history intact.

## Memory Retrieval

Retrieve an older fact by exact keywords using the ETAP 6 BM25 ranker. Compare the scored archive match with the recent window and the active model context.

## Context Pruning

Compare the size of the full fact projection with a context that keeps the newest observation per subject and field. The source transcript remains available for inspection.
