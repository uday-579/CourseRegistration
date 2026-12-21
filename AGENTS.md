# Project Instructions - Course Waitlist Assessment

The `assessment/` folder is the source of truth for this project.

## Mandatory Instructions
1. Read `assessment/REQUIREMENTS.md` before implementing anything.
2. Read the original assessment PDF whenever clarification is needed.
3. If `assessment/RUBRIC.md` exists, use it when evaluating submission quality. Never invent a rubric.
4. Follow all functional requirements, acceptance criteria, and scope boundaries.
5. Do not introduce functionality outside the assessment scope.
6. Do not silently change documented business assumptions.
7. Do not invent test results, review findings, or AI usage evidence.
8. Keep documentation synchronized with the actual implementation.
9. Verify code using actual build and test commands.
10. Preserve the original assessment requirements when suggesting architectural improvements.
11. Inspect the supplied starter project before changing its architecture.
12. Do not expose credentials, secrets, or sensitive information in prompts or documentation.
13. Use only fictional sample data.

## Technology Decisions
Preferred implementation when no starter project dictates otherwise:
- .NET 10, C#, ASP.NET Core Minimal API, in-memory storage, xUnit.
- Do not introduce PostgreSQL, Entity Framework, messaging systems, frontend frameworks, or unnecessary infrastructure unless the supplied starter requires them.
- A supplied starter overrides these defaults.

## Business Assumptions (initial policy; document and keep code and tests consistent)
- One course offering is in scope.
- A learner must have completed ALL required prerequisites to be eligible.
- Eligibility is checked at enrollment and again at promotion.
- An ineligible learner is rejected at enrollment time and never added to the waitlist.
- When a waitlisted learner is ineligible at promotion time, skip them for the current promotion and RETAIN their original queue entry and position. Continue to the next entry. They may be promoted at a later promotion if they have become eligible.
- Promote exactly one learner per opened seat.
- No queue-jumping: a new enrollment may take an open seat only if no eligible waitlisted learner is ahead of it. Enrollment first runs promotion for any open seat. If an eligible waitlisted learner exists, the new learner joins the back of the waitlist instead.
- Dropping a learner who is only waitlisted (not enrolled) returns a NotEnrolled result and changes nothing. Leaving the waitlist is out of scope.
- A learner who dropped may enroll again; they are treated as a new request (enrolled if a seat is free and nobody eligible is waiting, otherwise waitlisted at the back).
- A learner cannot be both enrolled and waitlisted, and cannot have duplicate enrollment or waitlist records.
- Course capacity must never be exceeded.
- Waitlist order uses a monotonic sequence number assigned inside the lock (never renumbered).
- Eligibility data (learner completed courses) can change only through a test/seed seam in the repository, not through a public endpoint.

## Concurrency Rules
- One synchronization owner: the service takes a single lock around each complete operation (check, mutate, promote). The repository does not add separate locks.
- Repository, service and lock must be singletons (or share one lock object). A per-request lock is a bug.
- Do not claim database transactions or distributed locking.

## Working Method
Before significant implementation changes: explain intended changes, affected files and why. Stop and wait for my approval after Prompts 1, 2 and 8.

After implementation: build, run the relevant tests, inspect failures, fix and add regression tests, and report actual verification results.

All implementation and documentation must be traceable to the assessment requirements.

## Logging (every prompt)
- The exact prompt I ran is saved by me in `docs/prompts/`.
- Do not write decisions on my behalf. Where a "developer decision" is needed, leave `TODO: developer decision` for me.