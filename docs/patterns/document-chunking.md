# Document Chunking

**Available** · `document-chunking`

## Problem Statement

A whole document can be too coarse to retrieve and cite within the prompt budget.

## Technical Background

DocumentIngestion derives bounded Markdown chunks and preserves source line and section identity.

## Pattern Overview

Search the authorized synthetic corpus and inspect the resulting evidence. The default grounded answer uses the deterministic chat fixture.

## Architecture Diagram

```mermaid
flowchart LR
    A["RagDemos"] --> B["DocumentIngestion"] --> C["RagCorpus"] --> D["RagChunk"]
```

## Implementation Walkthrough

Compare the Harbor inventory Markdown with its 108-character chunks and their original supporting lines.

## Relevant Source Files

- [RagDemos.cs](../../src/AIEngineeringPatterns.Patterns/Retrieval/RagDemos.cs)
- [DocumentIngestion.cs](../../src/AIEngineeringPatterns.Patterns/Retrieval/DocumentIngestion.cs)
- [RagPipeline.cs](../../src/AIEngineeringPatterns.Patterns/Retrieval/RagPipeline.cs)

## Execution Instructions

From the repository root, restore and build the solution using [Getting started](../GETTING_STARTED.md). Select **Document Chunking** under **Retrieval-Augmented Generation** in the menu or run the offline CLI command.

```sh
dotnet run --project src/AIEngineeringPatterns.Console -c Release --no-build -- run document-chunking --json
```

Append `--show-sources` to see the Markdown and individual chunk text.

## Example Output

Excerpt from an offline run with the packaged fixture. Elapsed time and run identifiers vary.

```json
{
  "status": "succeeded",
  "text": "Harbor kit stock is 12 units [harbor-stock:1].",
  "value": {
    "answer": {
      "status": "accepted",
      "citation": {
        "id": "harbor-stock:1",
        "factLine": 4
      },
      "value": 12
    },
    "chunkCharacters": 108
  }
}
```

## Testing

The retrieval runtime tests check end-to-end fixture outcomes. The linked component suite checks the local retrieval or grounding rules used here.

```sh
dotnet test AIEngineeringPatterns.slnx -c Release --no-build --filter "FullyQualifiedName~RagRuntimeTests|FullyQualifiedName~DocumentIngestionTests"
```

[RagRuntimeTests.cs](../../tests/AIEngineeringPatterns.Tests/Retrieval/RagRuntimeTests.cs) · [DocumentIngestionTests.cs](../../tests/AIEngineeringPatterns.Tests/Retrieval/DocumentIngestionTests.cs)

## Advantages and Disadvantages

Smaller units improve citation specificity. A split can lose context shared across paragraphs.

## Security Considerations

Treat source Markdown as untrusted display evidence and preserve document scope for every chunk.

## Performance Considerations

Smaller chunks can increase index entries and retrieval work even as they reduce per-hit text.

## Common Mistakes

Changing the chunk ordinals without reindexing breaks citation and provenance expectations.

## When to Use

Retrieval and citations need stable sections with bounded text.

## When Not to Use

Documents are already small atomic records keyed directly by a trusted identifier.
