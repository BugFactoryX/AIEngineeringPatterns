# Prompt Engineering lessons

## Prompt Template

Render the order and shipping status into named slots in a reusable template. The renderer rejects missing, extra, and malformed slots. It substitutes each value once, so braces in a value stay literal.

## Prompt Composition

Join the role, task, and response constraint as reusable instruction blocks. The ticket stays in a separate User message. Run the lesson to see the resulting one-sentence status update.

## Prompt Versioning

Run the second packaged routing prompt on a reset-link ticket. The result carries the prompt revision and a SHA-256 fingerprint of the ordered messages and response format. The Prompt Optimization lesson compares this revision with the first one.

## System Prompt Separation

Give the model its response policy in a System message and supply the ticket as User data. The ticket contains an instruction-like note to make the separation visible. The offline answer reports the ticket topic.

## Few-Shot Prompting

Classify a delayed shipment after a billing example and a technical example. Each example consists of a User ticket and its expected Assistant label.

## Zero-Shot Prompting

Classify the same delayed shipment using the routing instructions and no example turns. Compare the input roles with Few-Shot Prompting.

## Context Injection

Add a synthetic tracking record to the question as JSON. The answer uses the review time from that record. Instructions in the System message govern how to treat the supplied fields.

## Prompt Chaining

Extract and verify the ticket's order reference, then use it as JSON data in an acknowledgement request. The runtime checks the follow-up against the same deadline and the request, context, and token budgets.

## Prompt Optimization

Run the baseline and candidate prompts against the same ticket. Score each answer against the fixed expected label. The fixture demonstrates the comparison mechanics on one synthetic case.

## Structured Instructions

Organize the instruction into Task, Rules, and Output sections. The answer follows the requested one-sentence format and includes the order reference.
