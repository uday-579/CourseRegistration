# Prompt 13: Test Evidence and Limitations

- Date/time: 12-22-2026 00:50 AM
- Tool/model: Claude Sonnet 5.5 medium
- Commit: 

## Prompt

````text
```text
Create docs/TEST-EVIDENCE.md and docs/LIMITATIONS.md. Run the commands now so the output is current.

TEST-EVIDENCE.md:
1. Environment and .NET SDK version.
2. Restore, build and full test commands, each with its result.
3. Focused test commands (for example the concurrency tests).
4. Test scenario coverage mapped to the assessment's acceptance criteria.
5. Actual passed, failed and skipped counts.
6. Important regression tests.
7. Concurrency evidence: the run without the lock (expected failure), the run with the lock, and the repeated-run result.
8. Known test limitations.
Use real output. Do not fabricate.

LIMITATIONS.md: for each limitation that really applies, state current behaviour, why it is a limitation, and a possible improvement. Consider: in-memory data lost on restart; single-process lock only; no distributed locking; no persistence; no authentication; one offering only; no frontend or catalog; no deployment; no configurable policy engine; no way to leave the waitlist; eligibility depends on the learner data snapshot; any additional risk found in the review.
Do not implement anything to remove these limitations.
```
````

## Follow-up 1

````text
Remove L14 (README placeholder) from docs/LIMITATIONS.md and renumber if needed; it is a submission gap tracked as CR-1 and will be fixed in Prompt 14, not a system limitation. In docs/TEST-EVIDENCE.md, make sure today's run is clearly labelled as the final evidence run (commit 38b0cc7), above the earlier intermediate Run 7 and Run 9. Change nothing else, then stop.
````
