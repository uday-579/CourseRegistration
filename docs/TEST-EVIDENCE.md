# Test Evidence

**This is the final evidence run (2026-12-22, commit `38b0cc7`).** All results in sections 1 to 8 were produced by commands run for this document on that date and copied from the real output. Nothing is estimated. The earlier intermediate runs (Run 7, Run 9) are kept unchanged at the end of this file and are superseded by this run.

## 1. Environment

| Item | Value |
|---|---|
| Date/time of the run | 2026-12-22, started 00:34:16 +0530 |
| OS | Microsoft Windows [Version 10.0.26200.8875] |
| .NET SDK | `dotnet --version` -> `10.0.404` |
| Installed runtimes (`dotnet --list-runtimes`) | Microsoft.NETCore.App 8.0.27, 10.0.8, 10.0.15; Microsoft.AspNetCore.App 8.0.27, 10.0.8, 10.0.15 |
| Target framework | net10.0 (API project and test project) |
| Test framework | xUnit, with `Microsoft.AspNetCore.Mvc.Testing` 10.0.* for API tests |
| Repository state | commit `38b0cc7`; `git status --short` was empty before the run, so the source and tests were exactly the committed state |
| Working directory | repository root |

## 2. Restore, build and full test

| Command | Result |
|---|---|
| `dotnet clean CourseRegistration.slnx` | Build succeeded, 0 warnings, 0 errors |
| `dotnet restore CourseRegistration.slnx` | Restored `CourseRegistration.Api.csproj` and `CourseRegistration.Tests.csproj` |
| `dotnet build CourseRegistration.slnx --no-restore` | Build succeeded, 0 warnings, 0 errors (time elapsed 00:00:09.27) |
| `dotnet test CourseRegistration.slnx --no-build` | `Passed!  - Failed: 0, Passed: 179, Skipped: 0, Total: 179, Duration: 2 s` |

## 3. Focused test commands

Filter by test class (run with `--no-build`):

```
dotnet test CourseRegistration.slnx --no-build --filter "FullyQualifiedName~.<ClassName>"
```

| Test class | File | Passed | Failed | Skipped | Total |
|---|---|---|---|---|---|
| `ProjectSetupTests` | `ProjectSetupTests.cs` | 1 | 0 | 0 | 1 |
| `ModelValidationTests` | `Models/` | 34 | 0 | 0 | 34 |
| `InMemoryCourseRepositoryTests` | `Repositories/` | 24 | 0 | 0 | 24 |
| `CourseEnrollmentServiceTests` | `Services/` | 39 | 0 | 0 | 39 |
| `EnrollmentRequirementsTests` | `Scenarios/` | 26 | 0 | 0 | 26 |
| `DropRequirementsTests` | `Scenarios/` | 12 | 0 | 0 | 12 |
| `FifoPromotionRequirementsTests` | `Scenarios/` | 10 | 0 | 0 | 10 |
| `ConcurrencyRequirementsTests` | `Scenarios/` | 4 | 0 | 0 | 4 |
| `CourseOfferingEndpointTests` | `Endpoints/` | 29 | 0 | 0 | 29 |
| **Sum** | | **179** | **0** | **0** | **179** |

Concurrency group (7 tests: names containing `Concurren`):

```
dotnet test CourseRegistration.slnx --no-build --filter "FullyQualifiedName~Concurren"
```

Result: `Passed!  - Failed: 0, Passed: 7, Skipped: 0, Total: 7`. The seven tests are `ConcurrentEnrolls_NeverExceedCapacity_NoDuplicates_UniqueSequences`, `ConcurrentDrops_PromoteExactlyOnePerSeat`, `One_seat_and_many_simultaneous_eligible_enrolls_enroll_exactly_one_and_waitlist_the_rest_once`, `Simultaneous_duplicate_requests_from_one_learner_create_exactly_one_record`, `Simultaneous_duplicate_drops_succeed_once_and_promote_exactly_one_learner`, `Parallel_drops_and_enrolls_keep_every_invariant_and_preserve_fifo`, and `ConcurrentHttpEnrolls_NeverExceedCapacity`.

## 4. Coverage mapped to the acceptance criteria

Criteria are those in `assessment/REQUIREMENTS.md` section 3. Test names are from the files listed above.

| # | Acceptance criterion | Main tests |
|---|---|---|
| 1 | Enrollment succeeds when capacity remains and prerequisites are met | `Enrolls_when_capacity_is_available_and_prerequisites_are_met`, `Enroll_SeatFreeAndEligible_Enrolled`, `Enroll_Success_201_WithStatusInBody`, `Capacity_boundary_last_seat_is_enrolled_and_the_next_learner_is_waitlisted` |
| 2 | When full, an eligible learner joins the waitlist once | `Full_course_places_an_eligible_learner_on_the_waitlist`, `Duplicate_waitlist_request_creates_no_second_entry_and_keeps_position`, `Enroll_WhenFull_202_Waitlisted_WithPosition`, `One_seat_and_many_simultaneous_eligible_enrolls_...` |
| 3 | Duplicate enrollment requests create no duplicate records | `Duplicate_enrollment_request_creates_no_second_record`, `Already_enrolled_learner_cannot_also_join_the_waitlist_when_the_course_is_full`, `AddEnrollment_Duplicate_Throws_AndKeepsSingleRecord`, `Enroll_Duplicate_409_AlreadyEnrolled`, `Simultaneous_duplicate_requests_from_one_learner_...` |
| 4 | Drop opens a seat and promotes the earliest eligible waitlisted learner | `Enrolled_learner_drops_and_exactly_one_seat_opens`, `Earliest_eligible_learner_is_promoted_and_nobody_jumps_ahead_of_them`, `Successive_drops_promote_waiters_one_at_a_time_in_fifo_order`, `Only_one_learner_is_promoted_per_drop_...`, `EndToEnd_DropPromotesFifo_ThroughHttp` |
| 5 | Ineligible learners are not enrolled or promoted | `Ineligible_learner_is_rejected_and_never_enrolled_or_waitlisted`, `Ineligible_waiter_is_skipped_but_keeps_its_original_position`, `Next_eligible_learner_is_promoted_when_an_earlier_one_is_ineligible`, `Previously_ineligible_learner_is_promoted_at_a_later_promotion_...`, `Drop_with_only_ineligible_waiters_leaves_the_seat_open`, `Enroll_PrerequisiteNotMet_422` |
| 6 | Invalid requests and duplicate drops return clear results without corrupting state | `Invalid_learner_id_returns_InvalidRequest_and_changes_nothing`, `Invalid_offering_id_...`, `Repeated_drop_returns_NotEnrolled_...`, `Waitlisted_only_learner_gets_NotEnrolled_and_nothing_changes`, `A_series_of_failed_requests_leaves_state_untouched`, `Enroll_MalformedJson_400_WithStandardErrorBody` |
| 7 | Tests cover capacity, full capacity, duplicates, FIFO, prerequisite failure, invalid or repeated drops | All of the above; per-class counts in section 3 |
| 8 | Concurrency: preserve the locking pattern and add a focused concurrency test | The seven concurrency tests (section 3) and the lock-removal evidence (section 7) |
| 9 | AI use recorded | Not a test; see `docs/AI-USAGE.md` and `docs/AI-REVIEW.md` |

Additional rules from `AGENTS.md`, each with tests: no queue-jumping (`New_enrollment_does_not_take_an_open_seat_while_an_eligible_waitlisted_learner_exists`, `New_enrollment_may_take_an_open_seat_when_only_ineligible_learners_are_waiting`), re-enroll after drop (`Reenrolling_after_a_drop_...`, two tests), capacity less than or equal to zero rejected (`Offering_with_capacity_of_zero_or_less_cannot_be_created`), unknown learner on drop returns `LearnerNotFound` (`Drop_UnknownLearner_LearnerNotFound_NoStateChange`), singleton wiring (`Service_IsSingleton_...`, `Repository_IsSingleton_...`).

## 5. Actual counts

| Run | Passed | Failed | Skipped | Total |
|---|---|---|---|---|
| Full suite, first run of this document | 179 | 0 | 0 | 179 |
| Concurrency group, lock in place | 7 | 0 | 0 | 7 |
| Concurrency group, lock removed | 0 | 7 | 0 | 7 |
| Concurrency group, lock restored | 7 | 0 | 0 | 7 |
| Concurrency group, 50 repeated runs | 7 in each of 50 runs | 0 | 0 | 7 per run |
| Full suite, final run (after all of the above) | 179 | 0 | 0 | 179 |

No test is skipped or ignored.

## 6. Important regression tests

Tests that guard the rules most likely to break, and what they protect:

| Test | Guards |
|---|---|
| `New_enrollment_does_not_take_an_open_seat_while_an_eligible_waitlisted_learner_exists` | No queue-jumping (failed when the promote-before-enroll step was removed in Run 7) |
| `Ineligible_waiter_is_skipped_but_keeps_its_original_position`, `Previously_ineligible_learner_is_promoted_at_a_later_promotion_after_becoming_eligible`, `Learner_who_regains_eligibility_is_promoted_ahead_of_learners_who_joined_after_them` | Skip-and-retain and original queue position (the eligibility re-check removal made 12 tests fail in Run 7) |
| `Only_one_learner_is_promoted_per_drop_even_when_many_eligible_learners_wait` | Exactly one promotion per opened seat |
| `Repeated_drop_returns_NotEnrolled_and_does_not_promote_a_second_learner_or_corrupt_state` | Repeated drops do not promote twice |
| `Reenrolling_after_a_drop_joins_the_back_of_the_waitlist_when_the_course_is_full` | A re-enrollment is a new request |
| `Drop_UnknownLearner_LearnerNotFound_NoStateChange`, `Drop_KnownLearnerAlreadyDropped_StillNotEnrolled_NotLearnerNotFound` | The unknown-learner versus not-enrolled distinction |
| `A_series_of_failed_requests_leaves_state_untouched` | Failed requests never change state |
| `Sequences_AreStrictlyIncreasing_AndNeverReusedAfterRemoval`, `GetWaitlist_IsOrderedBySequence_NotInsertionOrder` | Monotonic sequence and FIFO order |
| The seven concurrency tests | Overbooking, duplicate records and double promotion under simultaneous requests (section 7) |
| `Enroll_MalformedJson_400_WithStandardErrorBody`, the status-code tests in `CourseOfferingEndpointTests` | The API status mapping and the single error shape |

## 7. Concurrency evidence

The service file `src/CourseRegistration.Api/Services/CourseEnrollmentService.cs` was identical to `git HEAD` before the test (`git diff --quiet HEAD -- <file>`), with `lock (_gate)` occurring 3 times. A backup copy was taken first.

**a) Lock removed** (every `lock (_gate)` replaced with `if (true)`; 0 occurrences during the test):

```
dotnet test CourseRegistration.slnx --filter "FullyQualifiedName~Concurren"
```

Result: `Failed!  - Failed: 7, Passed: 0, Skipped: 0, Total: 7`. All seven concurrency tests failed (expected):
- `CourseEnrollmentServiceTests.ConcurrentDrops_PromoteExactlyOnePerSeat`
- `CourseEnrollmentServiceTests.ConcurrentEnrolls_NeverExceedCapacity_NoDuplicates_UniqueSequences`
- `ConcurrencyRequirementsTests.Simultaneous_duplicate_drops_succeed_once_and_promote_exactly_one_learner`
- `ConcurrencyRequirementsTests.Simultaneous_duplicate_requests_from_one_learner_create_exactly_one_record`
- `ConcurrencyRequirementsTests.One_seat_and_many_simultaneous_eligible_enrolls_enroll_exactly_one_and_waitlist_the_rest_once`
- `ConcurrencyRequirementsTests.Parallel_drops_and_enrolls_keep_every_invariant_and_preserve_fifo`
- `CourseOfferingEndpointTests.ConcurrentHttpEnrolls_NeverExceedCapacity`

**b) Lock restored.** The file was copied back from the backup. `lock (_gate)` occurs 3 times, `diff -q` against the backup reported no difference, and `git diff --quiet HEAD -- <file>` confirmed it is identical to the committed original. The backup was deleted. `dotnet build CourseRegistration.slnx`: 0 warnings, 0 errors.

```
dotnet test CourseRegistration.slnx --no-build --filter "FullyQualifiedName~Concurren"
```

Result: `Passed!  - Failed: 0, Passed: 7, Skipped: 0, Total: 7`.

**c) Repeated runs** (lock in place), the same command repeated 50 times in a loop, 00:35:29 to 00:37:31:

Result: **all 50 of 50 runs reported `Passed: 7, Failed: 0, Skipped: 0, Total: 7`**. No flakiness was observed.

**d) Final full suite** after the above: `Passed: 179, Failed: 0, Skipped: 0, Total: 179` (duration 845 ms). `git status --short` afterwards showed no change under `src/` or `tests/`.

Note: `Simultaneous_duplicate_requests_from_one_learner_create_exactly_one_record` failed without the lock in this run and in Run 9, but passed without the lock in Run 7 (below), so its detection depends on timing; see section 8.

## 8. Known test limitations

- **One weak lock detector.** `Simultaneous_duplicate_requests_from_one_learner_create_exactly_one_record` passed with the lock removed in Run 7 and failed in Run 9 and in this run. The other concurrency tests failed consistently without the lock.
- **Concurrency tests depend on thread scheduling.** The start gate is deterministic (all workers are released together, with no `Task.Delay`), but the interleaving after release is up to the scheduler. Detection of a defect is therefore probabilistic; passing runs do not prove the absence of races.
- **Mutation checks are manual and one-off.** The lock-removal check was run by hand. The promote-before-enroll and eligibility re-check mutations were run only in Run 7 (below) and were not repeated for this document. No automated mutation testing is configured.
- **No code-coverage measurement was run**, so no coverage percentage is claimed.
- **HTTP-level concurrency is thin.** One endpoint test (`ConcurrentHttpEnrolls_NeverExceedCapacity`) exercises parallel HTTP enrolls; the heavier concurrency checks call the service directly.
- **The repository-exception path is untested.** Repository exceptions surfacing as a 500 (`docs/DESIGN.md` section 19) is from code reading and not covered by a test.
- **Time is not controlled.** Services use the real `TimeProvider.System`; tests check that timestamps are UTC, not their values.
- **Only in-memory behaviour is tested.** There is no persistence, no multi-process or load testing, and no performance testing.
- **The OpenAPI test is shallow.** It checks that the document is served in Development and contains one route string.
- **Sample HTTP requests were manual.** The curl sample runs (Prompt 6) were not automated; the endpoint tests cover the same status mapping.

---

## Earlier intermediate runs (kept unchanged; superseded by the final evidence run above, commit `38b0cc7`)

## Run 7 (after Prompt 7, intermediate)

- **Date/time recorded:** 2026-12-21 22:59:56 +0530. The runs below were made earlier in the same session, on the same date; individual run timestamps were not captured.
- **.NET SDK:** `dotnet --version` -> `10.0.404`
- **Working directory:** repository root (`C:\Github\CourseRegistration`)

### Full suite

Commands:

```
dotnet build CourseRegistration.slnx
dotnet test CourseRegistration.slnx --no-build
```

Results:

- Build: succeeded, 0 warnings, 0 errors.
- Tests: **Passed 179, Failed 0, Skipped 0, Total 179** (duration about 1 s).

### Mutation checks (temporary changes to `src/CourseRegistration.Api/Services/CourseEnrollmentService.cs`)

Each mutation was applied temporarily, the tests were run, and the file was then restored from a backup copy. After the last restore the file matched the backup (`diff -q`), `lock (_gate)` appeared 3 times again, and the full suite passed 179/0/0 (command as above, after a rebuild with 0 warnings and 0 errors).

| # | Mutation | Command | Result |
|---|---|---|---|
| M1 | Lock removed: `lock (_gate)` replaced with `if (true)` | `dotnet test CourseRegistration.slnx --filter "FullyQualifiedName~ConcurrencyRequirementsTests"` | Failed 3, Passed 1, Total 4 |
| M2 | Promotion before enrolling removed (the `while (OpenSeats(offering) > 0 && PromoteOne(offering) is not null) { }` line deleted, so queue-jumping is allowed) | `dotnet test CourseRegistration.slnx` | Failed 2, Passed 177, Total 179 (the failures included `New_enrollment_does_not_take_an_open_seat_while_an_eligible_waitlisted_learner_exists`) |
| M3 | Eligibility re-check at promotion removed (`if (learner is null \|\| !IsEligible(offering, learner)) continue;` changed to `if (learner is null) continue;`) | `dotnet test CourseRegistration.slnx` | Failed 12, Passed 167, Total 179 |

M1 failures: `Simultaneous_duplicate_drops_succeed_once_and_promote_exactly_one_learner`, `One_seat_and_many_simultaneous_eligible_enrolls_enroll_exactly_one_and_waitlist_the_rest_once`, `Parallel_drops_and_enrolls_keep_every_invariant_and_preserve_fifo`.

### Stability run (concurrency scenario tests, 10 consecutive runs)

Command (repeated 10 times, after a successful build):

```
dotnet test CourseRegistration.slnx --no-build --filter "FullyQualifiedName~ConcurrencyRequirementsTests"
```

Result: all 10 runs reported **Passed 4, Failed 0, Skipped 0, Total 4** (durations 75-142 ms).

### Note on one concurrency test

With the lock removed (M1), `Simultaneous_duplicate_requests_from_one_learner_create_exactly_one_record` **still passed** (it was the 1 test that passed in that run). It is therefore not a lock detector on its own; the other three concurrency tests are the ones that caught the missing lock.

---

## Run 9 (after Prompt 9, intermediate)

- **Date/time:** run sequence started 2026-12-21 23:33:20 +0530. The 50-run loop ran 23:34:16 to 23:36:41 (+0530).
- **.NET SDK:** `dotnet --version` -> `10.0.404`
- **Working directory:** repository root (`C:\Github\CourseRegistration`)
- **Scope:** verification only. No production code or tests were changed. Before the run, `git status --short` was empty and `git diff --quiet HEAD -- src tests` confirmed `src/` and `tests/` were identical to the last commit.
- **Review input:** the only finding in the Prompt 8 independent review is CR-1 (submission documentation incomplete). It is accepted and deferred, so no fix was made in this step.

### Clean, restore, build, test

Commands, in order:

```
dotnet clean CourseRegistration.slnx
dotnet restore CourseRegistration.slnx
dotnet build CourseRegistration.slnx --no-restore
dotnet test CourseRegistration.slnx --no-build
```

Results:

- Clean: succeeded, 0 warnings, 0 errors.
- Restore: restored both projects (`CourseRegistration.Api`, `CourseRegistration.Tests`).
- Build: succeeded, 0 warnings, 0 errors.
- Tests: **Passed 179, Failed 0, Skipped 0, Total 179** (duration 2 s).

### Concurrency tests (7 tests selected by `FullyQualifiedName~Concurren`)

```
dotnet test CourseRegistration.slnx --no-build --filter "FullyQualifiedName~Concurren"
```

Baseline: **Passed 7, Failed 0, Skipped 0, Total 7**. The seven tests are:

- `CourseEnrollmentServiceTests.ConcurrentEnrolls_NeverExceedCapacity_NoDuplicates_UniqueSequences`
- `CourseEnrollmentServiceTests.ConcurrentDrops_PromoteExactlyOnePerSeat`
- `ConcurrencyRequirementsTests.One_seat_and_many_simultaneous_eligible_enrolls_enroll_exactly_one_and_waitlist_the_rest_once`
- `ConcurrencyRequirementsTests.Simultaneous_duplicate_requests_from_one_learner_create_exactly_one_record`
- `ConcurrencyRequirementsTests.Simultaneous_duplicate_drops_succeed_once_and_promote_exactly_one_learner`
- `ConcurrencyRequirementsTests.Parallel_drops_and_enrolls_keep_every_invariant_and_preserve_fifo`
- `CourseOfferingEndpointTests.ConcurrentHttpEnrolls_NeverExceedCapacity`

### Lock-removal proof

Temporary change to `src/CourseRegistration.Api/Services/CourseEnrollmentService.cs`: every `lock (_gate)` replaced with `if (true)` (3 occurrences before, 0 during the mutation). A backup copy of the file was taken first.

Lock removed:

```
dotnet test CourseRegistration.slnx --filter "FullyQualifiedName~Concurren"
```

Result: **Failed 7, Passed 0, Skipped 0, Total 7.** All seven concurrency tests failed.

Note: in this run `Simultaneous_duplicate_requests_from_one_learner_create_exactly_one_record` also failed. In Run 7 it passed with the lock removed. Its ability to detect a missing lock therefore depends on timing, which is consistent with the Run 7 note that it is not a lock detector on its own.

Lock restored:

- The file was restored from the backup. `lock (_gate)` occurs 3 times again, `diff -q` against the backup reported no difference, and `git diff --quiet HEAD -- <file>` confirmed it is identical to the committed original. The backup was then deleted.
- `dotnet build CourseRegistration.slnx`: succeeded, 0 warnings, 0 errors.
- `dotnet test CourseRegistration.slnx --no-build --filter "FullyQualifiedName~Concurren"`: **Passed 7, Failed 0, Skipped 0, Total 7.**

### 50-run stability (concurrency tests)

Command, repeated 50 times in a loop (after the build above):

```
dotnet test CourseRegistration.slnx --no-build --filter "FullyQualifiedName~Concurren"
```

Result: all **50 of 50** runs reported **Passed 7, Failed 0, Skipped 0, Total 7**. No flakiness observed.

### Final full run (after restore)

```
dotnet test CourseRegistration.slnx --no-build
```

Result: **Passed 179, Failed 0, Skipped 0, Total 179** (duration 1 s). `git status --short` showed no changes to `src/` or `tests/`.
