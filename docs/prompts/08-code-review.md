# Prompt 8: Independent Code Review

- Date/time: 2026-12-21 23:16  
- Tool/model: GitHub Copilot (Fusion standard)
- Commit: 

> This was a new session in a different tool (GitHub Copilot, Fusion standard) with no earlier context, used as an independent reviewer. Prompts 1–7 and 9 onward were run in Claude.

## Prompt

```text
Act as a senior .NET engineer reviewing this implementation. Do not modify any files.

Read assessment/REQUIREMENTS.md and AGENTS.md first. Inspect production code, tests, API contracts and documentation.

Review areas:
1. Requirement coverage. 2. Domain model correctness. 3. Enrollment rules. 4. Prerequisite validation. 5. Duplicate prevention. 6. Capacity enforcement. 7. FIFO ordering and the no-queue-jumping rule. 8. Ineligible learner handling. 9. Drop behaviour. 10. Promotion behaviour. 11. State consistency, including partial updates on failure. 12. Concurrency and synchronization, including DI lifetimes and lock ownership. 13. Repository design. 14. Service design. 15. Dependency injection. 16. API status codes and error responses. 17. Test completeness and quality, including whether tests could pass while the code is wrong. 18. Maintainability. 19. Unnecessary complexity. 20. Scope compliance.

For every finding give: ID, severity (Critical, High, Medium, Low), file and method, problem, why it matters, a reproduction scenario, recommended fix, and a suggested regression test. Classify each as Accepted, Needs discussion, or Not a valid finding. Do not invent problems. If an area has no issues, say so.

Conclude with: overall assessment, requirement gaps, most important risks, and recommended fixes in priority order.
```

## Follow-up messages

None. The record-keeping message sent afterwards is not part of the step (see the standing instruction in docs/AI-USAGE.md).