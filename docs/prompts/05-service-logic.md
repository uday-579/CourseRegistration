# Prompt 5: Implement Enrollment and Waitlist Business Logic

- Date/time: 12-21-2026 10:35 PM
- Tool/model: Claude Sonnet Medium
- Commit: 

## Prompt

````text
## PROMPT 5: Implement Enrollment and Waitlist Business Logic

```text
Implement ICourseEnrollmentService and CourseEnrollmentService. Inspect existing interfaces before modifying them.

1. Enroll learner:
- Validate offering and learner identifiers; confirm both exist.
- Prevent duplicate enrollment and duplicate waitlist entries.
- Check prerequisite eligibility; reject ineligible learners (never waitlist them).
- First run promotion for any open seat, so a new learner cannot jump an eligible waitlisted learner.
- If a seat is free and no eligible waitlisted learner is ahead, enroll. Otherwise add the eligible learner to the back of the waitlist.
- Return a clear result describing the outcome.

2. Drop learner:
- Confirm the offering exists and the learner is currently enrolled.
- A learner who is only waitlisted, never registered, or already dropped gets a NotEnrolled result and no state change.
- Remove the enrollment, open one seat, and trigger promotion.
- The result states whether a waitlisted learner was promoted and who.

3. Promote:
- Process waitlist entries in sequence order.
- Recheck prerequisite eligibility at promotion time.
- If ineligible, skip the learner for this promotion but retain their entry and position, then continue to the next entry.
- Promote at most one learner per open seat, remove them from the waitlist, and confirm they are not in both lists.
- If no eligible learner exists, leave the seat open.

4. Read operations: current enrollment and waitlist (FIFO order).

Invariants: enrollment count never exceeds capacity; no duplicate enrollment or waitlist records; never both enrolled and waitlisted; ineligible learners never enrolled or promoted; FIFO among eligible learners; a failed operation leaves state unchanged (validate before mutating).

Concurrency: one lock in the service around the complete business operation (check, mutate, promote). Service, repository and lock are singletons. No overlapping locks.

Explain responsibilities, business rules, the promotion algorithm, the concurrency approach and tradeoffs. Build and run tests. Do not claim verification without actual execution evidence.
```
````

## Follow-up 1

````text
Decisions on your open points:
1. Drop with an unknown learner ID returns LearnerNotFound (404 later in the API). A known learner who is only waitlisted, never registered, or already dropped keeps NotEnrolled. Update the service, add or adjust a test for each case, and replace the TODO in docs/PLAN.md with this decision.
2. Silent promotion on enroll: keep the behaviour and do not change EnrollResult. Note it as a tradeoff in docs/PLAN.md for now; it will go into DESIGN.md and LIMITATIONS.md later.
3. Keep the service tests you wrote now.
Run dotnet build and dotnet test, report the real counts, then stop and wait for my next prompt.
````

## Follow-up 2

````text
Decisions on your open points:
1. Drop with an unknown learner ID returns LearnerNotFound (404 later in the API). A known learner who is only waitlisted, never registered, or already dropped keeps NotEnrolled. Update the service, add or adjust a test for each case, and replace the TODO in docs/PLAN.md with this decision.
2. Silent promotion on enroll: keep the behaviour and do not change EnrollResult. Note it as a tradeoff in docs/PLAN.md for now; it will go into DESIGN.md and LIMITATIONS.md later.
3. Keep the service tests you wrote now.
Run dotnet build and dotnet test, report the real counts, then stop and wait for my next prompt.
````
