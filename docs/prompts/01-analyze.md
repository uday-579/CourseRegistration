# Prompt 1: Analyze the Assessment and Existing Project

- Date/time: 12-21-2012
- Tool/model: Claude Sonnet Medium
- Commit: 

## Prompt

````text
## PROMPT 1: Analyze the Assessment and Existing Project (STOP for approval)

```text
You are acting as a senior .NET software architect and engineering mentor.

First, read:
- assessment/REQUIREMENTS.md
- assessment/Course-Registration-Assessment.pdf, if available
- assessment/RUBRIC.md, if available
- AGENTS.md

Inspect the entire existing repository before proposing an implementation.

Tasks:
1. Identify whether a starter project exists.
2. Inspect its solution structure, project files, interfaces, data models, persistence, and existing tests.
3. Identify existing conventions that must be preserved.
4. Map every assessment requirement to an implementation component and test.
5. Identify missing requirements and risks.
6. Propose a minimal architecture for the feature.
7. Define the domain entities and their responsibilities.
8. Define repository and service boundaries.
9. Define the API contract, if an API is appropriate, including the mapping of each result to an HTTP status code.
10. Define enrollment, drop, prerequisite, and promotion workflows, including the no-queue-jumping rule in AGENTS.md.
11. Explain how FIFO promotion works (monotonic sequence number) and how a skipped ineligible learner keeps their position.
12. Explain how concurrent requests are prevented from overbooking (single service-level lock, singleton lifetimes).
13. Identify the test scenarios, including how a learner's eligibility changes in tests (test seam).
14. Identify all required documentation.

Use the business assumptions in AGENTS.md unless the starter or assessment requires a change. If you think an assumption should change, say why and wait.

Expected output: repository analysis, requirements traceability matrix, proposed architecture, entity design, service and repository responsibilities, API endpoint proposal with status codes, business-rule assumptions, concurrency strategy, test plan, documentation plan, risks and tradeoffs.

Do not implement anything. Do not create or modify files. Wait for my approval before proceeding.
```
````

## Follow-up 1

````text
Approved, with these answers and update the plan accordingly

1. Unknown learner: 404 Not Found, with the standard error body. 422 is only for a known learner who fails the prerequisite rule.
2. Status codes: 201 Created for Enrolled and 202 Accepted for Waitlisted, with the status also in the body. Keep the rest of the mapping as proposed: 400 invalid input, 404 unknown learner, 409 duplicate, 422 prerequisite failed.
3. Keep GET /course as a read-only endpoint (capacity, enrolled list, waitlist in order). It is a verification aid, not a new feature.
4. Drop returns 200 with the dropped learner and the promoted learner ID, or null if nobody was promoted.

Do not change AGENTS.md. Update docs/PLAN.md with these four decisions and nothing else. Do not create or change any code, project or test files. Stop after updating PLAN.md and wait for my next prompt.
````
