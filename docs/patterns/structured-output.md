# Structured Output lessons

## JSON Output

Request native JSON object mode from a model with a declared JSON capability. Parse the answer as a single JSON object.

## JSON Schema Validation

Check the keys, value types, allowed labels, and required fields with the packaged ticket route schema.

## Typed Structured Output

Validate the object against the schema and deserialize it into a C# ticket route with typed fields.

## Output Parsing

Read a single fenced JSON block and reject unrelated text or an ambiguous envelope. Parse the contents as a JSON object.

## Output Validation

Check the response in sequence for JSON syntax, schema compliance, and business validity. The result identifies the layer that rejected an answer.

## Invalid Output Recovery

The fixture initially returns a numeric priority. Local validation rejects it, and one repair request regenerates the JSON from the same ticket. Validate the repair before returning an accepted value.

## Schema-Constrained Generation

Send the packaged schema through the provider's declared structured-output capability. Check the returned object locally as well.

## Extract-Validate-Transform

Extract a ticket route, validate its structure and business rules, then map it to a dispatch queue and a review deadline. The demonstration returns data for a dispatch without changing external state.

## Deterministic Business Validation

Use the synthetic order records to check the relationship between category, order reference, and urgency. A schema-valid response can still fail these checks.
