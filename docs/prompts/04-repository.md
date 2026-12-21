# Prompt 4: Implement the In-Memory Repository

- Date/time: 12-21-2026 10:25 PM
- Tool/model: Claude Sonnet Medium
- Commit: TODO

## Prompt

````text
## PROMPT 4: Implement the In-Memory Repository

```text
Implement the repository layer. Inspect existing repository conventions first.

Create an ICourseRepository abstraction and an InMemoryCourseRepository, unless the starter already provides an equivalent.

It must support:
1. Retrieving a course offering.
2. Retrieving a learner.
3. Retrieving enrolled learners.
4. Retrieving waitlist entries in FIFO (sequence) order.
5. Adding and removing an enrollment.
6. Adding and removing a waitlist entry.
7. Checking whether a learner is enrolled or waitlisted.
8. A seeding/test seam to add learners and update a learner's completed courses (no public endpoint).

Data integrity:
- No duplicate enrollment or waitlist records for the same learner and offering.
- Do not expose mutable internal collections (return snapshots).
- Data stays internally consistent; waitlist ordering is deterministic.

Thread safety: per AGENTS.md, the service owns the single lock around each complete operation. The repository must NOT add separate overlapping locks. Explain this choice and confirm that it is registered as a singleton.

Seed data: minimal and fictional, only so the application is runnable. Make it include one offering with small capacity, a prerequisite course, and learners who are eligible and not eligible. Do not create a course catalog.

Build and run existing tests. Report the actual results.
```
````

## Follow-up 1

````text
Please restore the repository checks as permanent tests in tests/CourseRegistration.Tests/Repositories/InMemoryCourseRepositoryTests.cs, covering the same cases: duplicate and conflict rules, sequence ordering, snapshot isolation, repeated removes, the seam, and singleton registration across scopes. Change no production code. Run dotnet build and dotnet test and report the real counts. Then stop and wait for my next prompt.
````
