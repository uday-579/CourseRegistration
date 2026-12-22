# AI Review Record

This documents the review work that actually took place in this project. Sources: the review output (kept verbatim at the end of this file), the developer's decisions in `docs/AI-USAGE.md`, `docs/TEST-EVIDENCE.md`, and `git log`. Only findings that occurred are listed.

**Labels used.** *AI-generated* = produced by an AI tool (the reviewer, the final auditor, or Claude during development). *Developer* = a decision, finding or validation by the developer. *Code change* = an actual change in the repository.

## 1. Purpose
Obtain an independent check of the implementation, its tests and its documentation from a tool that had no access to the development session, and record what was found, decided and verified.

## 2. Scope
The independent review (Prompt 8) covered the 20 areas listed in the prompt: requirement coverage, domain models, enrollment rules, prerequisite validation, duplicate prevention, capacity, FIFO and no-queue-jumping, ineligible learners, drop, promotion, state consistency, concurrency and DI lifetimes, repository and service design, DI, API status codes, test quality, maintainability, unnecessary complexity, and scope compliance. The follow-up (Prompt 9) handled the review's findings and added a concurrency proof. Issues found during development (section 5.2), the developer's own findings (section 5.3) and the final audit (section 5.4) are included for completeness.

## 3. Files and components inspected
The review prompt told the reviewer to read `assessment/REQUIREMENTS.md` and `AGENTS.md` first, then inspect production code, tests, API contracts and documentation. The review output names components (domain models, repository, service, DI, API, tests) and links `README.md`, `docs/DESIGN.md`, `docs/LIMITATIONS.md` and `docs/AI-REVIEW.md`; it does not list individual source files. Developer: the review ran on the state at commit `829895b` (after Prompt 7, 179 tests). No separate file list was kept.

## 4. Approach
- **Independent review (Prompt 8).** Run in a separate session, in a different tool: GitHub Copilot (Fusion standard), with no earlier context. The reviewer was told not to modify files. Prompt text: `docs/prompts/08-code-review.md`. All other prompts ran in Claude Sonnet 5.5 (medium effort).
- **Handling the review (Prompt 9, Claude).** Read the review, confirmed there was nothing to fix, changed no code or tests, ran a temporary lock-removal proof and 50 concurrency runs, and recorded Run 9 in `docs/TEST-EVIDENCE.md`. The developer's instruction for that step was: implement only approved findings; approved findings: none.
- **Developer's own validation of the review.** Developer: I compared the reviewer's claims with my own `dotnet test` run (179 passed) and with the Prompt 9 lock-removal proof. I did not do a separate line-by-line code review. I checked that CR-1 was true by opening the empty documents.
- **Final audit (Prompt 15).** A fresh session audited the whole repository against the assessment without changing files; its findings were handled in Prompt 16 (section 5.4).

## 5. Findings

### 5.1 Findings from the independent review
One finding, **CR-1**. Per area, the reviewer reported (AI-generated; not independently re-reviewed by the developer unless noted in section 4):

| Area | Reviewer result |
|---|---|
| Requirement coverage | Complete in implementation and focused tests |
| Domain model correctness | No issue found |
| Enrollment rules | Correct, including duplicate and prerequisite handling |
| Prerequisite validation | All required prerequisites must be completed; rechecked during promotion |
| Duplicate prevention | Prevented through service checks and repository guards |
| Capacity enforcement | Service prevents overbooking; tested invariants confirm it |
| FIFO and no queue-jumping | Correct (monotonic sequences; promotes before accepting a new enrollment) |
| Ineligible learner handling | Correct skip-and-retain behaviour |
| Drop behaviour | Correctly distinguishes NotEnrolled, unknown learner and success |
| Promotion behaviour | Exactly one eligible learner per seat opening |
| State consistency | No partial-update issue found in normal execution paths |
| Concurrency and synchronization | Repository and service are singletons; service owns the complete-operation lock |
| Repository design | Appropriate storage-only design |
| Service design | Rules centralised; API stays thin |
| Dependency injection | Lifetimes consistently singleton |
| API status codes and responses | Clear and consistent; malformed JSON gets a standard 400 |
| Test completeness and quality | Strong functional, concurrency, model, repository, endpoint and mutation coverage |
| Maintainability | Generally clear and traceable |
| Unnecessary complexity | None found |
| Scope compliance | No frontend, database, catalog or unrelated infrastructure |

**No issue was reported in any area except documentation (CR-1).**

### 5.2 Other issues found during development (AI-generated, not from the independent review)
Found by Claude while working, recorded in `docs/AI-USAGE.md`:
- **OBS-1** (Prompts 7 and 9): the test `Simultaneous_duplicate_requests_from_one_learner_create_exactly_one_record` is not a reliable lock detector.
- **DEV-1** (Prompt 2): `Microsoft.AspNetCore.Mvc.Testing` resolved to 11.0.1, which is not compatible with net10.0 (restore error NU1202).
- **DEV-2** (Prompt 6): after adding endpoint tests the build failed with CS1061 (`UseEnvironment` not found).
- **DEV-3** (Prompt 10): the first draft of `docs/DESIGN.md` contained an unmeasured line-count figure.

### 5.3 Findings from my own review of each step (developer)
- **DR-1 (Prompt 1):** the first attempt built code before the plan was approved. Rejected and restarted.
- **DR-2 (Prompt 4):** temporary repository checks were deleted, so the evidence could not be rerun. Asked for permanent tests.
- **DR-3 (Prompt 5):** the unknown-learner drop returned NotEnrolled. I decided LearnerNotFound.
- **DR-4 (Prompt 13):** LIMITATIONS listed the missing README as a system limitation. Removed it, as it was a submission gap (CR-1).
- **DR-5 (Prompt 14):** the planned demo asked to waitlist an ineligible learner, which the design forbids. Corrected to show a 422.

### 5.4 Final audit (Prompt 15) and fixes (Prompt 16)
The final audit (AI-generated, fresh session) found no functional defect; its restore, build and test run matched `docs/TEST-EVIDENCE.md` (179 passed, 0 failed, 0 skipped). Its findings and the developer's decisions:
- **FA-1:** unfilled decision cells and stale sections in `docs/AI-USAGE.md`. Accepted; fixed in Prompt 16 and by the developer.
- **FA-2:** stray file `docs/final-curls-tested` (curl commands with expected results, not captured output). Accepted; deleted in Prompt 16.
- **FA-3:** no test asserting the service is a singleton. **DR-6 (developer):** I checked and `Service_IsSingleton_SharingTheSingletonRepository` already exists (`CourseEnrollmentServiceTests.cs`). Classified as not a valid finding; the auditor confirmed its search had missed the test. No test added.
- **FA-4:** the test seam is not documented as single-threaded setup only. Accepted; one sentence added to `docs/LIMITATIONS.md` L9.
- Other audit notes (commit-message typos, trimming `docs/AI-USAGE.md`) were not acted on: rewriting history or restructuring the record late was judged riskier than the issue.

### Findings table

| Finding | Severity | Source (AI / developer) | Decision | Reason | Fix | Regression Test | Verification |
|---|---|---|---|---|---|---|---|
| **CR-1** Submission documentation incomplete: `README.md` placeholder; `docs/DESIGN.md`, `docs/LIMITATIONS.md`, `docs/AI-REVIEW.md` empty | Medium (reviewer's rating) | AI: GitHub Copilot (Fusion standard), Prompt 8 | Accepted, deferred; resolved in Prompt 14 (developer) | Valid, but documentation is scheduled for Prompts 10, 12, 13 and 14. No code findings to fix. | Documentation written: docs/DESIGN.md (Prompt 10), docs/AI-REVIEW.md (Prompt 12), docs/TEST-EVIDENCE.md and docs/LIMITATIONS.md (Prompt 13), README.md (Prompt 14). No code change. | None added. The reviewer suggested a repository-level documentation check or CI verification. Developer decision: not adopted. CI is out of scope for this assessment; documentation completeness is checked in the final audit (Prompt 15). | Prompt 9: `dotnet build`/`test` 179 passed, 0 failed, 0 skipped (no code changed). DESIGN.md checked by file checks only (Prompt 10). README commands and API examples run in Prompt 14. |
| **OBS-1** Duplicate-request concurrency test is a weak lock detector | Not rated | AI: Claude (mutation check, Prompt 7; reconfirmed Prompt 9) | Kept the overlapping tests (developer) | Other concurrency tests do detect a missing lock; the weakness is noted rather than hidden. | None. Noted in `docs/TEST-EVIDENCE.md` (Run 7 and Run 9). | None | Run 7: with the lock removed it still passed. Run 9: with the lock removed it failed (7 of 7 concurrency tests failed). Detection is timing-dependent. |
| **DEV-1** Package version incompatible with net10.0 (NU1202) | Not rated | AI: Claude, found via the restore error (Prompt 2) | Accepted (developer, Prompt 2) | Build and test checked by developer ("Build and test checked by me") | Code change: `Microsoft.AspNetCore.Mvc.Testing` pinned to `10.0.*` | None (build-level issue) | Restore succeeded; build 0 warnings, 0 errors; 1 test passed |
| **DEV-2** CS1061 in endpoint test file | Not rated | AI: Claude, found by a failed build (Prompt 6) | Accepted (developer, Prompt 6) | Test-file compile error | Code change: added `using Microsoft.AspNetCore.Hosting;` to the test file | None (compile error) | Build succeeded, 0 warnings, 0 errors; 127 passed, 0 failed. A test run made right after the failed build used the old assembly and was not counted. |
| **DEV-3** Unmeasured figure in the DESIGN.md draft | Not rated | AI: Claude removed it itself (Prompt 10); developer confirmed keeping only measured numbers | Accepted (developer) | Documentation must not state unmeasured figures | Documentation change: figure removed; only the measured test count is cited | None | File check only; no build or test run |
| **FA-3** No service singleton test | Not rated | AI: final audit (Prompt 15) | Not a valid finding (developer, DR-6) | The test `Service_IsSingleton_SharingTheSingletonRepository` already exists | None | Existing test | Located in `CourseEnrollmentServiceTests.cs` in Prompt 16; the auditor confirmed its search had missed it |

## 6. Severity
- CR-1: **Medium**, as rated by the reviewer. Developer: I agree with Medium. It does not affect behaviour, but missing documents could fail the submission.
- No critical or high-severity functional defect was reported by the review or the final audit.
- OBS-1, DEV-1 to DEV-3 and the audit findings were not given a severity by anyone; none is assigned here.

## 7. Accepted
- **CR-1**: the reviewer classified it "Accepted"; the developer accepted it and deferred the fix (`docs/AI-USAGE.md`, Prompt 8 row). **Resolved in Prompt 14.**
- **DEV-1, DEV-2, DEV-3**: accepted with their fixes (Prompts 2, 6, 10).
- **OBS-1**: accepted as a known weakness; no change made.
- **FA-1, FA-2, FA-4**: accepted and fixed in Prompt 16.

## 8. Modified before implementation
None recorded. The only adjustment to CR-1 was timing (deferred to the documentation prompts). The reviewer's suggested documentation check was not adopted (see the CR-1 row).

## 9. Rejected
- No finding from the independent review was rejected.
- **FA-3** from the final audit was rejected as not valid after checking (DR-6).
- A separate rejection, the discarded first attempt at Prompt 1 (DR-1), is a process matter, not a review finding; see `docs/AI-USAGE.md` section 7.

## 10. Reasons
- CR-1 deferred: "Valid, but documentation is scheduled for Prompts 10, 12, 13 and 14. No code findings to fix." (`docs/AI-USAGE.md`).
- Nothing else needed a code fix: the reviewer reported no functional defect and the Prompt 9 checks agreed (below).
- OBS-1 kept: the test overlaps with others that do fail without the lock, and the weakness is documented.
- FA-3 rejected: the test it asked for already exists.

## 11. Fixes implemented
- **For the independent review:** no code or test changes. Prompt 9 confirmed `src/` and `tests/` were identical to the last commit (`git diff --quiet HEAD -- src tests`).
- **Documentation for CR-1:** `docs/DESIGN.md` (Prompt 10); this file (Prompt 12); `docs/TEST-EVIDENCE.md` and `docs/LIMITATIONS.md` (Prompt 13); `README.md` (Prompt 14). CR-1 is resolved in Prompt 14.
- **For the final audit:** documentation fixes only (Prompt 16): `docs/AI-USAGE.md` brought up to date, `docs/final-curls-tested` deleted, one sentence added to `docs/LIMITATIONS.md` L9. No code or test changes.
- **Other code changes during development:** the package pin (DEV-1) and the added `using` (DEV-2).

## 12. Regression tests added
None for the independent review or the final audit: there was no functional defect to reproduce. The reviewer's suggested documentation check was not implemented. The concurrency tests used in the Prompt 9 proof already existed (added in Prompts 5, 6 and 7).

## 13. Verification performed
Executed in Prompt 9 (AI-run by Claude, developer's counts recorded as "179/179 on my run" in `docs/AI-USAGE.md`); full commands and output are in `docs/TEST-EVIDENCE.md`, Run 9. SDK `10.0.404`.
- `dotnet clean`, `dotnet restore`, `dotnet build`: succeeded, 0 warnings, 0 errors. `dotnet test`: **179 passed, 0 failed, 0 skipped**.
- **Lock removed** (`lock (_gate)` replaced with `if (true)`): the 7 concurrency tests all failed (7 failed, 0 passed). **Lock restored**, file identical to the committed original: 7 passed, 0 failed.
- **50 runs** of the 7 concurrency tests: all 50 passed (7 passed, 0 failed each). No flakiness observed.
- Earlier, in Prompt 7: three mutation checks (lock removed: 3 of 4 scenario concurrency tests failed; promotion-before-enroll removed: 2 failed; eligibility re-check removed: 12 failed) and 10 stability runs, all recorded in `Run 7`.
- Later, in Prompt 13: the final evidence run (commit `38b0cc7`) repeated the clean build, full test run, lock-removal proof and 50 concurrency runs with the same results. In Prompt 15 the auditor's own restore, build and test run matched it.

The reviewer's own statement that the solution builds with zero warnings and passes 179/179 was reported by the reviewer; it was not run in the review session by this project's tooling. The Prompt 9 runs above confirm the same counts.

## 14. Remaining risks
- **Documentation (CR-1) is resolved in Prompt 14.** No automated documentation check exists, so the documents are not checked automatically against the code.
- **OBS-1:** one duplicate-request concurrency test cannot be relied on to detect a missing lock; the other concurrency tests can.
- **Unverified statement:** `docs/DESIGN.md` section 19 (repository exceptions surfacing as a 500) comes from code reading and is not covered by a test.
- **Design limitations** recorded in `docs/DESIGN.md` section 22: in-memory only, single process, one global lock, fixed seed data, no leave-waitlist, no authentication.
- **Review independence:** the review was one session in one tool. Developer: accepted as enough for this assessment. The review was backed up by my own test run, the Prompt 9 concurrency proof and the final audit.

---

## Raw output: Prompt 8 independent review (fresh session)

_Copied verbatim from the review session. Only links were made relative and headings demoted; wording unchanged. The mentions of "TODO placeholder" below are the reviewer's words about the state at the time._

### Findings

#### CR-1 — Medium — Submission documentation is incomplete
- **Files:** [README.md](../README.md), [docs/DESIGN.md](DESIGN.md), [docs/LIMITATIONS.md](LIMITATIONS.md), [docs/AI-REVIEW.md](AI-REVIEW.md)
- **Method:** N/A — documentation deliverables
- **Problem:** [README.md](../README.md) remains a TODO placeholder, while the design, limitations, and independent AI-review documents are empty.
- **Why it matters:** The implementation satisfies many functional requirements, but the submission does not contain setup/run instructions, an implementation design, documented limitations, or a review record. This conflicts with the assessment deliverables and makes the solution harder to evaluate and operate.
- **Reproduction:** Open [README.md](../README.md), [docs/DESIGN.md](DESIGN.md), [docs/LIMITATIONS.md](LIMITATIONS.md), or [docs/AI-REVIEW.md](AI-REVIEW.md).
- **Recommended fix:** Document the build/run/test commands, architecture and synchronization model, scope boundaries, the in-memory limitations, and independent review status.
- **Suggested regression test:** Add a repository-level documentation check, or CI verification, confirming the README contains runnable commands and required documents are non-empty.
- **Classification:** **Accepted**

### Area Review

- **Requirement coverage:** Complete in implementation and focused tests.
- **Domain model correctness:** No issue found. Models are immutable and constructor-validated.
- **Enrollment rules:** Correct, including duplicate and prerequisite handling.
- **Prerequisite validation:** All required prerequisite IDs must be completed. Rechecked during promotion.
- **Duplicate prevention:** Enrolled and waitlisted states are prevented through service checks and repository guards.
- **Capacity enforcement:** The service prevents overbooking and tested invariants confirm capacity.
- **FIFO and no queue-jumping:** Correctly uses monotonic sequences and promotes before accepting a new enrollment.
- **Ineligible learner handling:** Correct skip-and-retain behavior.
- **Drop behaviour:** Correctly distinguishes NotEnrolled, unknown learner, and successful drop.
- **Promotion behaviour:** Promotes exactly one eligible learner per seat opening.
- **State consistency:** No partial-update issue was found in normal execution paths.
- **Concurrency and synchronization:** The repository and service are singletons, and the service owns the complete-operation lock.
- **Repository design:** Appropriate storage-only design with snapshot reads and repository integrity checks.
- **Service design:** Business rules are centralized and the public API remains thin.
- **Dependency injection:** Repository and service lifetimes are consistently singleton.
- **API status codes and responses:** Status mapping is clear and consistent; malformed JSON is handled with a standard 400 response.
- **Test completeness:** Strong functional, concurrency, model, repository, endpoint, and mutation coverage.
- **Maintainability:** Production code is generally clear and traceable.
- **Unnecessary complexity:** None found.
- **Scope compliance:** No frontend, database, catalog, or unrelated infrastructure introduced.

### Overall Assessment

The implementation is functionally strong. The full solution builds with zero warnings and passes **179/179 tests**. Core registration, waitlist, promotion, concurrency, and API behavior match the documented requirements.

The only accepted finding concerns incomplete submission documentation. No critical or high-severity functional defect was found.

### Requirement Gaps

- README setup and run instructions remain TODO placeholders.
- Design documentation is empty despite being part of the plan.
- Limitations documentation is empty.
- Independent AI-review documentation is empty.

### Most Important Risks

- A reviewer may not be able to discover or run the application from repository documentation.
- Architectural and in-memory-state limitations are only partially documented.
- If documentation remains incomplete, the submission may fail the deliverable requirements despite correct code.

### Recommended Fixes in Priority Order

1. Complete [README.md](../README.md) with setup, build, run, test, and API-use instructions.
2. Populate [docs/DESIGN.md](DESIGN.md) with architecture, state flow, locking, queue policy, and API behavior.
3. Complete [docs/LIMITATIONS.md](LIMITATIONS.md).
4. Complete [docs/AI-REVIEW.md](AI-REVIEW.md) with the independent review of implementation and tests.
