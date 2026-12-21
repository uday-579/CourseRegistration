# Prompt 7: Create Comprehensive xUnit Tests

- Date/time: 12-21-2026 11:15 PM
- Tool/model: Claude Sonnet Medium
- Commit: 

## Prompt

````text
## PROMPT 7: Create Comprehensive xUnit Tests

```text
Create focused automated tests. Use xUnit and existing conventions. Derive the cases from assessment/REQUIREMENTS.md and AGENTS.md, not from reading the implementation. Do not change production code just to make a test pass without identifying the underlying issue and telling me.

Enrollment:
1. Succeeds when capacity is available.
2. Fails when prerequisites are not met.
3. Full course adds an eligible learner to the waitlist.
4. Duplicate enrollment creates no duplicate record.
5. Duplicate waitlist request creates no duplicate record.
6. Invalid learner ID and invalid offering ID return clear results (including null/blank).
7. Already enrolled learner cannot join the waitlist.
8. Ineligible learner is never waitlisted.
9. Capacity 1 and capacity boundary behaviour; capacity <= 0 rejected.
10. Re-enroll after drop follows the rules in AGENTS.md.
11. No queue-jumping: a new enrollment does not take an open seat while an eligible waitlisted learner exists.

Drop:
12. Enrolled learner drops successfully and exactly one seat opens.
13. Not-enrolled learner and waitlisted-only learner get a clear NotEnrolled result with no state change.
14. Repeated drop does not corrupt state.
15. Unknown offering on drop returns a clear result.
16. Drop with no eligible waiter leaves the seat open.

FIFO promotion:
17. Earliest eligible learner is promoted; a later learner is not promoted ahead of an earlier eligible one.
18. Ineligible learner is skipped and retained with the original position.
19. Next eligible learner is promoted when an earlier one is ineligible.
20. A previously ineligible learner is promoted at a later promotion after becoming eligible (via the test seam).
21. A promoted learner is removed from the waitlist and is not in both lists.
22. Only one learner is promoted per drop.

Data integrity (assert after scenarios using one shared invariant helper):
23. Enrollment never exceeds capacity.
24. No duplicate enrollment or waitlist records.
25. Failed requests do not change state.

API level (a few tests through WebApplicationFactory):
26. Status codes and bodies for enroll (enrolled, waitlisted, duplicate, prerequisite fail, not found, bad request) and drop.

Concurrency (focused):
27. One seat, many simultaneous eligible enroll requests: exactly one enrolled, capacity not exceeded, the rest waitlisted exactly once with unique sequence numbers.
28. Parallel drops and enrolls keep the invariants.
Use deterministic synchronization (Barrier or ManualResetEventSlim), not Task.Delay.

Output: test files, behaviour-describing names, assertions on both results and state, and actual execution output with real passed, failed and skipped counts.
```
````

## Follow-up 1

````text
Keep both test sets; do not prune. Add a section to docs/TEST-EVIDENCE.md titled "Run 7 (after Prompt 7, intermediate)" with: the exact commands, the date and time, the .NET SDK version (run dotnet --version), the 179/0/0 counts, the three mutation results, the 10x stability run, and a note that Simultaneous_duplicate_requests_from_one_learner_create_exactly_one_record still passed with the lock removed, so it is not a lock detector on its own. Use only results you actually ran. Change no code or tests. Then stop.
````
