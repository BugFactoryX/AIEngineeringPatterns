# Tool Calling lessons

## Basic Tool Calling

The model proposes a catalog lookup. The host checks the SKU, executes the lookup, and returns the result in a correlated tool message. The model then writes the final answer.

## Sequential Tool Calling

The first lookup returns a related SKU. The host allows the next lookup only when its target matches that verified result and the second round's scope.

## Parallel Tool Calling

The model proposes two independent catalog lookups in one turn. The host runs both read-only calls within the parallel limit and returns observations in proposal order.

## Conditional Tool Selection

The model chooses whether the question needs catalog data. It can answer without a tool when no lookup is necessary. The stock question in this fixture triggers a lookup.

## Tool Registry

The host resolves a proposal by its stable registered name and uses the associated schemas and execution policy. The registry owns executable definitions.

## Tool Argument Validation

The offline model supplies a numeric SKU. JSON Schema rejects it before dispatch. The final model answer summarizes the policy outcome.

## Tool Result Processing

The catalog adapter projects a typed record into sellable stock. It validates the public result before passing it back through the model's tool-message channel.

## Dynamic Tool Discovery

At execution, the registry discovers tools within the run's catalog-read scope. Only matching definitions enter the model's offer.

## Tool Execution Authorization

The model proposes a registered lookup with a valid SKU outside this run's scope. The host records the denial and dispatches no tool.

## Tool Retry and Error Handling

The first read attempt returns a synthetic transient failure. The host retries once with the same operation ID. The deadline and attempt limits apply throughout.

## Tool Call Deduplication

Two proposals have distinct call IDs but equivalent arguments. The host normalizes the arguments, executes the operation once, and correlates the result with both calls.

## Human Approval Before Tool Execution

The menu asks for approval of the exact simulation. In the CLI, supply `--approve-tool simulate_reservation:KIT-1042` to approve that SKU. A default offline run demonstrates denial. An approved operation only changes the run's in-memory reservation ledger.
