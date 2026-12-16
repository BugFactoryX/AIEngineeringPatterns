# Retrieval-Augmented Generation lessons

## Basic RAG

Ask for the Harbor kit stock. The demo parses packaged Markdown, searches the authorized chunks, selects a typed stock fact, and dispatches a single buffered fixture request. Compare the rendered answer with the cited document and line.

## Semantic Search

Search for “Quay supply.” The fixture maps quay to the same concept as harbor and supply to the same concept as stock. Inspect the positive cosine score for a chunk with no exact query terms. This checks the configured concept mapping and retrieval path.

## Vector Search

Search the in-memory chunk vector index for Trail stock. Compare the vectors with their cosine scores. Zero and nonpositive similarities contribute no vector hits, and equal scores use the stable chunk ID.

## Keyword Search

Search for Harbor storage degrees and inspect BM25 scores. Frequent terms score differently from rare terms. The scoring collection includes only authorized documents that match the metadata filter.

## Hybrid Search

Compare BM25 and cosine scores for Harbor dispatch. Reciprocal rank fusion combines rank positions using a fixed constant of 60. The lesson shows the fused order and the order after reranking.

## Document Chunking

Compare the Harbor inventory Markdown with its 108-character chunks. Each chunk preserves the lines that support its facts and has an ID derived from the source and section order.

## Embedding Generation

Inspect the query embedding, a returned chunk embedding, and the fixture revision. The offline provider marks a small fixed vocabulary of synthetic concepts. Its output qualifies deterministic plumbing and supports repeatable tests.

## Metadata Filtering

Search equipment documents for stock. Inspect the IDs admitted to both indexes and the excluded bulletin. Workspace and reader access apply before the topic filter and scoring.

## Query Rewriting

Search for “wkshp hrs” and compare the normalized query with “repair opening.” The replacement table operates on whole terms before keyword retrieval.

## Query Expansion

Search for “Ridge shipping.” The original terms remain in the query and the search also considers trail and dispatch. Inspect the added terms and ranked chunks.

## Reranking

Compare the first-pass lexical rank of the Harbor bulletin with the second-pass rank of the validated stock fact. The reranker uses the requested subject and fact field. Retrieval scores and both orders remain visible.

## Context Assembly

Inspect the projection submitted to the model. The context admits complete facts and their source IDs within UTF-8 and estimated input-token limits. The run can abstain when no complete fact fits.

## Citation Grounding

Ask for the Trail kit warranty. The fixture returns a citation ID and value. The host checks both against the same submitted fact before displaying an answer, and traces the accepted ID to its original source line.

## Retrieval Evaluation

Compare actual keyword, vector, and hybrid rankings against fixed document labels. The evaluator reports Precision, Recall, Precision@3, Recall@3 and Mean Reciprocal Rank, plus exact metadata filter checks and known citation-gate decisions. Missing denominators are represented as null in case scores. The measured gate accuracy applies to the packaged fixtures.

## Contextual Retrieval

Compare the same Trail dispatch search against body-only chunks and chunks indexed with their document title, heading, and registered subject. That added text helps retrieve a shipping paragraph that omits its subject.
