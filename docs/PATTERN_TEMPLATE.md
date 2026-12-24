# Pattern guide template

Name the registered pattern and put its guide in `docs/patterns/<pattern-id>.md`. The first line is `# <catalog name>`, followed by the availability and ID. Include every heading below. Document a runnable example only after the runner and its applicable tests pass. Planned patterns use category notes.

| Heading | Evidence to include |
| --- | --- |
| Problem Statement | The concrete recurring problem. |
| Technical Background | The needed terms, contracts and prerequisites. |
| Pattern Overview | The pattern's role in this runnable lesson. |
| Architecture Diagram | A Mermaid flow tracing real components or data from the implementation. |
| Implementation Walkthrough | The scenario and significant decisions in execution order. |
| Relevant Source Files | Relative links to the actual owning code and assets. |
| Execution Instructions | The offline command, menu location and any qualified live setup. |
| Example Output | Include one fenced `json` excerpt of the default offline result with its text and relevant evidence. Use the actual property names and leading array entries in order. Describe variable values such as elapsed time outside the excerpt. |
| Testing | Useful unit and integration test coverage and test paths. |
| Advantages and Disadvantages | A concrete trade-off in the implementation. |
| Security Considerations | Input and output trust boundaries, authorization and side effects where relevant. |
| Performance Considerations | The main resource costs and limits. State the scope of any measurements. |
| Common Mistakes | An implementation error and its likely consequence. |
| When to Use | The condition that justifies this pattern. |
| When Not to Use | A scenario where a simpler or different approach serves the task. |

[Pattern index](PATTERN_INDEX.md) · [Qualification](ai/qualification.md)
