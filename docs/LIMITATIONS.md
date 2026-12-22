# Limitations and Follow-up Risks

Each item states the current behaviour, why it is a limitation, and a possible improvement. **None of these improvements have been implemented**, and none were attempted. Items marked *(assessment scope)* are deliberate exclusions from `assessment/REQUIREMENTS.md` section 4; the rest are design or process limitations of this implementation. Behaviour described here matches `docs/DESIGN.md`.

## Design and runtime limitations

### L1. In-memory data is lost on restart
- **Current behaviour:** enrollments, the waitlist, learner records and the sequence counter live in process memory (`InMemoryCourseRepository`, `_lastSequence` in the service). A restart returns the app to its seed data (one offering, capacity 2, six fictional learners).
- **Why it is a limitation:** there is no persistence, so no registration survives a restart and there is no history or audit trail.
- **Possible improvement:** a durable store behind `ICourseRepository`, with the sequence number persisted or derived from stored entries so FIFO order survives a restart. (A database was out of scope for this assessment.)

### L2. The lock is single-process only; there is no distributed locking
- **Current behaviour:** one in-process `lock` in `CourseEnrollmentService` makes each operation atomic. No database transactions and no distributed locking are used or claimed.
- **Why it is a limitation:** if the service ran as more than one instance, each would have its own lock and its own store, so capacity could not be enforced across instances.
- **Possible improvement:** with a shared store, use database transactions or row-level locking (or a distributed lock) to protect the check, mutate and promote sequence.

### L3. One global lock limits throughput
- **Current behaviour:** every enroll, drop and read (`GetState`) takes the same lock.
- **Why it is a limitation:** all requests are serialized. This is correct for one offering but would not scale to many offerings or heavy read traffic.
- **Possible improvement:** a lock per offering, and reads from a snapshot or a read-optimized path.

### L4. No authentication or authorization
- **Current behaviour:** any caller can enroll or drop any learner by sending a learner id. Unknown learner ids return 404 (`LearnerNotFound`), so a caller can tell whether a learner exists. *(assessment scope: no identity integration)*
- **Why it is a limitation:** callers are not verified, so a caller can act for another learner and probe which learner ids exist.
- **Possible improvement:** authenticate callers, derive the learner id from the identity, and avoid disclosing whether an id exists.

### L5. One offering, with fixed seed data
- **Current behaviour:** the routes take an offering id, but only the seeded offering (`offering-cs201`) exists. There are no endpoints to create offerings or learners, and capacity cannot be changed. *(assessment scope: one offering only, no catalog)*
- **Why it is a limitation:** the service cannot be used for any other course without changing code.
- **Possible improvement:** create and manage offerings and learners through a separate, authorized administration feature.

### L6. No frontend, no course catalog, no deployment infrastructure
- **Current behaviour:** the repository has an API and tests only. There is no UI, no catalog, no Dockerfile, no CI pipeline, and the OpenAPI document is served only in the Development environment. *(assessment scope)*
- **Why it is a limitation:** the project can only be exercised through HTTP calls or tests on a developer machine.
- **Possible improvement:** out of scope for this assessment; a UI, hosting configuration and a CI pipeline would be separate work.

### L7. No configurable policy engine
- **Current behaviour:** the rules are fixed in code: all prerequisites must be completed, ineligible waitlisted learners are skipped and retained, one learner is promoted per seat, and no queue-jumping. *(assessment scope)*
- **Why it is a limitation:** changing a policy (for example removing an ineligible learner from the queue instead of retaining them) needs a code change and new tests.
- **Possible improvement:** none planned. A configurable policy would conflict with the assessment's instruction not to build one.

### L8. No way to leave the waitlist
- **Current behaviour:** a learner who is only waitlisted and calls drop gets `NotEnrolled` (404) and nothing changes.
- **Why it is a limitation:** a waitlisted learner cannot withdraw. They stay queued, and are promoted if a seat opens and they are eligible.
- **Possible improvement:** a separate leave-waitlist operation with its own result and tests. (Out of scope per the project's business assumptions.)

### L9. Eligibility depends on a learner data snapshot
- **Current behaviour:** eligibility is computed from the `CompletedCourseIds` held in the repository, at enrollment and again at promotion. Those records change only through the repository seam (`SetCompletedCourses`), which no endpoint exposes.
- **Why it is a limitation:** the service never reads a real records system, so a learner's eligibility is only as current as the stored snapshot. Tests change eligibility through the seam to simulate a records update. The test seam is for single-threaded setup and is not called inside the service lock.
- **Possible improvement:** read completed courses from an authoritative source, with a defined policy for records that change while a learner is queued.

### L10. A permanently ineligible learner stays queued
- **Current behaviour:** under skip-and-retain, an ineligible waitlisted learner keeps their place and is skipped at every promotion until they become eligible.
- **Why it is a limitation:** there is no expiry and no notification, so such entries can accumulate and the position numbers shown for others do not tell a learner how likely promotion is.
- **Possible improvement:** an expiry or periodic review of long-skipped entries, with notification.

### L11. Silent promotion on enroll
- **Current behaviour:** before a new learner is enrolled, `Enroll` promotes eligible waitlisted learners into any open seat (the no-queue-jumping rule). `EnrollResult` does not report those promotions.
- **Why it is a limitation:** the response to one learner's request changes other learners' status without telling the caller. This was an accepted tradeoff (`docs/PLAN.md`, `docs/DESIGN.md` section 21).
- **Possible improvement:** include promoted learner ids in the enroll result, or raise an event or notification for each promotion.

### L12. Unexpected repository exceptions surface as a 500
- **Current behaviour:** the repository throws `InvalidOperationException` if asked to break an invariant (duplicate record, unknown id, duplicate sequence). The service prevents these, and there is no global exception handler, so one would surface as a framework 500.
- **Why it is a limitation:** this is based on **code reading and is not covered by a test** (`docs/DESIGN.md` section 19). The path is believed unreachable through the service.
- **Possible improvement:** a test that forces the exception, and a global handler that returns the standard error body.

## Test and process limitations
See also `docs/TEST-EVIDENCE.md` (section 8) for test-specific limits.

### L13. One concurrency test is a weak lock detector
- **Current behaviour:** `Simultaneous_duplicate_requests_from_one_learner_create_exactly_one_record` passed with the lock removed in Run 7 and failed in Run 9 and in the final run.
- **Why it is a limitation:** whether it catches a missing lock depends on thread timing, so it cannot be relied on alone. The other concurrency tests failed consistently without the lock.
- **Possible improvement:** a deterministic variant that forces the interleaving, or a stress loop around the duplicate-request case.
