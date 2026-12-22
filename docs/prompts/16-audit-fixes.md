# Prompt 16: Audit Fixes

- Date/time: 12-22-2026 09:05 AM
- Tool/model: Claude Sonnet 5.5 (medium effort)
- Commit: 

## Prompt

````text
Prompt 16: fix approved audit findings. Change only what is listed.
1. docs/AI-USAGE.md: extend sections 1, 2, 5, 6, 8, 9 and 10 to Prompts 12-14; realign rows 12 and 13 in the section 3 table so date and tool are in the right columns; fill the Commit column from git log for every row (no "pending"). Leave the Decision and Reason cells for Prompts 12-14 as they are; I will fill them.
2. Delete docs/final-curls-tested.
3. Check whether a test already resolves ICourseEnrollmentService from two scopes and asserts the same instance. If one exists, tell me its name and change nothing. If not, add that one test, run dotnet build and dotnet test, and add a short "Run 16" section to docs/TEST-EVIDENCE.md with the real counts.
4. docs/LIMITATIONS.md L9: add one sentence that the test seam is for single-threaded setup and is not called inside the service lock.
Do not change any other file. Report files changed and real results, then stop.
````
