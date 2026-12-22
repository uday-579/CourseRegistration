# Prompt 14: Final README

- Date/time: 12-22-2026 12:43 AM
- Tool/model: Claude Sonnet 5.5 (medium effort)
- Commit: 

## Prompt

````text
Create or update the root README.md. It must help an assessor understand, run, test and review this project in a few minutes. Target about two pages.

Before writing, run each command you plan to list (restore, build, test, run) in Windows PowerShell, and call the API for each example. Use only commands and responses you actually ran. If something fails, report it instead of omitting it.

Sections, in this order:
1. Project title and assessment objective (2-3 lines).
2. Feature summary.
3. Technology stack, with the .NET SDK version you verified.
4. Quick start: prerequisites, restore, build, test, run (PowerShell). State the URL/port and how to open the OpenAPI page if configured.
5. Running only the concurrency tests.
6. Seed data: seeded offering, learner and prerequisite IDs, and which learners are eligible or ineligible.
7. API endpoints with request and response examples as Invoke-RestMethod in PowerShell, copied from real runs.
8. Demo walkthrough: fill the course, show an ineligible learner rejected with 422 (never waitlisted), waitlist eligible learners, drop a learner, and show who is promoted and the new waitlist order. Explain in one or two lines that skip-and-retain (a queued learner who becomes ineligible) cannot be triggered through the API and is shown by named tests in docs/TEST-EVIDENCE.md.
9. Behaviour and business assumptions as short bullets: enrollment, drop, FIFO promotion, prerequisite rule, ineligible-learner policy (skip and retain), no queue-jumping, duplicate handling. Link to docs/DESIGN.md for detail.
10. Architecture overview and project structure (brief).
11. Documentation links: docs/DESIGN.md, docs/AI-USAGE.md, docs/AI-REVIEW.md, docs/TEST-EVIDENCE.md, docs/LIMITATIONS.md, assessment/REQUIREMENTS.md.
12. AI use disclosure: two lines pointing to the AI records.
13. Known limitations: a short list, linking to docs/LIMITATIONS.md.

Rules:
- Do not state test counts in the README; link to docs/TEST-EVIDENCE.md.
- The README must agree with the actual endpoints, paths and status codes.
- For examples that return 4xx, show how to see the status and body (for example Invoke-WebRequest with -SkipHttpErrorCheck in PowerShell 7, or a try/catch in Windows PowerShell 5.1). State which PowerShell version the examples use.
- OpenAPI is served as JSON at /openapi/v1.json in Development only; say so and do not imply a UI page exists.
- Confirm that bin/ and obj/ are ignored and that no secrets are present.
- Stop the API process after the examples and confirm nothing is left running.
- Do not add features or change code. Change only README.md, and tell me if a command or example reveals a code problem. Then stop and wait for my next prompt.
````

## Follow-up 1

````text
CR-1 is now resolved. Update docs/AI-REVIEW.md only:
- Findings table, CR-1 row: Fix = "Documentation written: docs/DESIGN.md (Prompt 10), docs/AI-REVIEW.md (Prompt 12), docs/TEST-EVIDENCE.md and docs/LIMITATIONS.md (Prompt 13), README.md (Prompt 14). No code change." Verification = add "README commands and API examples run in Prompt 14."
- Section 11 and section 14: remove the statements that README.md and LIMITATIONS.md are still placeholders; say CR-1 is resolved in Prompt 14.
- Section 7: add "CR-1 resolved (Prompt 14)".
Do not change the raw review output at the end, which is a historical record. Change nothing else, then stop.
````
