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
