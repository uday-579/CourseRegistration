# Prompt 9: Review Findings and Concurrency Proof

- Date/time: 12-21-2026 11:45 PM
- Tool/model: Claude Sonnet Medium
- Commit: 

## Prompt

````text
Context: Prompt 8 was an independent code review run in a separate tool (GPT) with no access to this session. Its full output is in docs/AI-REVIEW.md under "Raw output: Prompt 8 independent review (fresh session)". Read it before you start.

Review the findings from the previous code review. Implement only the findings I list as approved: none. The review's only finding, CR-1 (submission documentation incomplete), is accepted but deferred: README.md, docs/DESIGN.md, docs/LIMITATIONS.md and docs/AI-REVIEW.md will be written in Prompts 10, 12, 13 and 14. Do not write or change any of that documentation now, and make no production code or test changes.

Instructions:
1. Confirm there is nothing to fix, and that the only file you will change is docs/TEST-EVIDENCE.md.
2. For each meaningful bug, add a failing regression test first, then fix the underlying issue (not the symptom). There are no approved bugs in this step, so this should not apply. If you find one anyway, stop and tell me instead of fixing it.
3. Preserve all agreed business rules. No new features, no silent API contract changes, no unrelated refactoring.

Concurrency proof:
- Temporarily remove the lock, run the concurrency tests and show that they fail. Then restore the lock, confirm the service file matches the original, and show that they pass.
- Run the concurrency tests about 50 times and report any flakiness.

Verification: run dotnet clean, dotnet restore, dotnet build and dotnet test.

Add the results to docs/TEST-EVIDENCE.md as "Run 9 (after Prompt 9, intermediate)" with the exact commands, date and time, .NET SDK version (dotnet --version), the lock-removal results, the 50-run results, and the real passed, failed and skipped counts.

Report: findings fixed, findings intentionally not fixed and why, files changed, tests added or updated, and actual build and test results. Do not invent test evidence. Update documentation only if the implementation or decisions changed.
````

## Follow-up 1

None
