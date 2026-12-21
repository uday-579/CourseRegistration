# Prompt 10: Design Specification

- Date/time: 12-21-2026 11:55 PM
- Tool/model: Claude Sonnet Medium
- Commit: 

## Prompt

````text
```text
Create docs/DESIGN.md. It must describe the actual implementation, not an idealized design. Compare it with docs/PLAN.md and note what changed and why.

Sections:
1. Overview and objective. 2. Scope and non-goals. 3. Technology stack. 4. Architecture and service boundaries. 5. Domain models. 6. Repository responsibilities. 7. Service responsibilities. 8. API endpoints, contracts and HTTP status mapping. 9. Enrollment workflow. 10. Drop workflow. 11. Waitlist promotion workflow. 12. Prerequisite eligibility rules. 13. FIFO ordering (monotonic sequence). 14. Ineligible learner handling (skip and retain). 15. Capacity and enrollment invariants. 16. Duplicate prevention and the no-queue-jumping rule. 17. Concurrency and synchronization (single service lock, singleton lifetimes). 18. Persistence approach (in-memory). 19. Error handling. 20. Key assumptions. 21. Tradeoffs. 22. Known limitations.

Include a Mermaid flowchart or sequence diagram showing enrollment, full-course waitlisting, drop, the eligibility check, FIFO promotion and skipping an ineligible learner.

Do not claim database transactions or distributed locking. Keep it concise and proportionate (about two to three pages plus diagrams).
```
````

## Follow-up 1

````text
Answers to your review points:
1. Removing the unmeasured figure was right; keep only measured numbers.
2. Section 19 (repository exceptions as 500): keep it, but label it "from code reading; not covered by a test". Do not add a handler or a test.
3. Section 22 additions (no create endpoints; 404 reveals whether a learner exists): keep them. They will also go into LIMITATIONS.md in Prompt 13.
4. Keep the PLAN.md comparison as an appendix.
5. If section 21 does not already include "silent promotion on enroll" (my Prompt 5 decision), add it.
Change only docs/DESIGN.md, then stop.
````
