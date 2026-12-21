# Design: Course Waitlist

This describes the implementation as built (179 tests passing at the last recorded run, see `docs/TEST-EVIDENCE.md`). Differences from `docs/PLAN.md` are listed in the [appendix](#appendix-changes-from-docsplanmd).

## 1. Overview and objective
A small ASP.NET Core service that handles **enrollment, dropping and FIFO waitlist promotion for one course offering** with an in-memory store. It is the bounded slice described in `assessment/REQUIREMENTS.md`, not a registration platform.

## 2. Scope and non-goals
In scope: enroll, drop, waitlist promotion, prerequisite eligibility, and read endpoints for the current enrollment and waitlist.
Not built (per the assessment): frontend, course catalog, payments, identity or authentication, multi-term registration, deployment infrastructure, a database, a configurable policy engine, and any way to leave the waitlist without being enrolled.

## 3. Technology stack
.NET 10, C#, ASP.NET Core Minimal API, in-memory storage, xUnit with `WebApplicationFactory`. Only extra package: `Microsoft.AspNetCore.OpenApi` (OpenAPI document served in Development only). No starter project existed, so the defaults in `AGENTS.md` applied.

## 4. Architecture and service boundaries
```
src/CourseRegistration.Api/
  Endpoints/     CourseOfferingEndpoints   thin HTTP layer: parse body, call service, map outcome to status
  Contracts/     result types + request/response DTOs
  Services/      CourseEnrollmentService   all business rules AND the single lock
  Repositories/  InMemoryCourseRepository  storage only, no rules, no locks; SeedData
  Models/        CourseOffering, Learner, Enrollment, WaitlistEntry (+ internal Guard)
tests/CourseRegistration.Tests/              models, repository, service, scenarios, endpoints
```
Dependencies point one way: Endpoints -> Service -> Repository -> Models. The service is the only place rules live and the only place a lock exists.

## 5. Domain models
All are `sealed`, immutable, and validate in their constructors, so an existing object is always valid.

| Model | Fields | Rules |
|---|---|---|
| `CourseOffering` | `Id`, `CourseCode`, `Capacity`, `RequiredPrerequisiteCourseIds` | `Capacity > 0`; ids valid; prerequisite set copied |
| `Learner` | `Id`, `Name`, `CompletedCourseIds` | id valid; name non-blank |
| `Enrollment` | `Id` (Guid), `OfferingId`, `LearnerId`, `EnrolledAtUtc` | non-empty Guid; UTC timestamp |
| `WaitlistEntry` | `Id` (Guid), `OfferingId`, `LearnerId`, `Sequence` (long), `AddedAtUtc` | `Sequence > 0`; UTC timestamp |

A valid identifier is non-blank with no leading or trailing whitespace (rejected, never trimmed, so `"CS101 "` cannot become a second key). Timestamps must have `DateTimeKind.Utc`.

## 6. Repository responsibilities
`ICourseRepository` is storage plus structural integrity. It returns **snapshots** (new lists, never internal collections), returns the waitlist ordered by `Sequence`, and **throws** `InvalidOperationException` if asked to violate an invariant: duplicate enrollment or waitlist entry, a learner in both lists, unknown offering or learner, or a duplicate sequence. Remove operations return `false` and change nothing when there is no matching record. It has **no locks**.

The seed/test seam (`AddOffering`, `AddLearner`, `SetCompletedCourses`) is on the concrete `InMemoryCourseRepository` only, not the interface, and no endpoint uses it. `SeedData` creates one fictional offering (`offering-cs201`, capacity 2, prerequisite `CS101`), four eligible learners and two ineligible ones.

## 7. Service responsibilities
`ICourseEnrollmentService` exposes `Enroll`, `Drop` and `GetState` (a consistent snapshot of capacity, enrolled learners and the waitlist). It validates input, applies every rule, owns the monotonic sequence counter, and returns result objects (never exceptions) for expected failures.

## 8. API endpoints, contracts and status mapping
Routes are under `/api/course-offerings/{offeringId}`. Request body for both POSTs: `{ "learnerId": "..." }`.

| Endpoint | Outcome | Status |
|---|---|---|
| `POST /enrollments` | Enrolled | 201 |
| | Waitlisted (body has `waitlistPosition`) | 202 |
| | InvalidRequest (blank, padded, missing or malformed id/body) | 400 |
| | OfferingNotFound / LearnerNotFound | 404 |
| | AlreadyEnrolled / AlreadyWaitlisted | 409 |
| | PrerequisiteNotMet (known learner) | 422 |
| `POST /drops` | Dropped (`droppedLearnerId`, `promotedLearnerId` or `null`) | 200 |
| | InvalidRequest | 400 |
| | OfferingNotFound / LearnerNotFound / NotEnrolled | 404 |
| `GET /enrollments` | capacity, count, learner ids | 200 (404 unknown offering) |
| `GET /waitlist` | entries with `position`, `learnerId`, `sequence`, in FIFO order | 200 (404 unknown offering) |

Every response body carries the outcome name in `status`. All errors use one shape: `{ "status": "<Outcome>", "message": "<text>" }`. A drop of a known learner who is waitlisted-only, never registered or already dropped is `NotEnrolled`; an unknown learner id is `LearnerNotFound`. Both are 404, and `status` tells them apart.

## 9. Enrollment workflow
All steps run inside the lock; nothing is mutated until every check has passed.

1. Blank or whitespace-padded offering or learner id -> `InvalidRequest`.
2. Unknown offering -> `OfferingNotFound`; unknown learner -> `LearnerNotFound`.
3. Already enrolled -> `AlreadyEnrolled`; already waitlisted -> `AlreadyWaitlisted`.
4. Missing any prerequisite -> `PrerequisiteNotMet`. The learner is **never** waitlisted, even when the course is full.
5. Give any open seat to eligible waitlisted learners first (promotion, see 11).
6. If a seat is still open, no eligible waiter exists: enroll (`Enrolled`).
7. Otherwise add to the back of the waitlist with the next sequence number (`Waitlisted`, position reported).

## 10. Drop workflow
1. Blank id -> `InvalidRequest`. Unknown offering -> `OfferingNotFound`. Unknown learner -> `LearnerNotFound`.
2. Known learner not in the enrolled set (waitlisted-only, never registered, or already dropped) -> `NotEnrolled`, no state change.
3. Otherwise remove the enrollment, run **one** promotion, and return the dropped learner and the promoted learner id (or `null`).

## 11. Waitlist promotion workflow
`PromoteOne` does nothing if no seat is open. Otherwise it walks the waitlist in ascending `Sequence`, re-checks eligibility at that moment, skips any ineligible entry, and promotes the first eligible one: remove its waitlist entry, then add the enrollment (so a learner is never in both lists). At most one learner is promoted per call; if nobody is eligible the seat stays open.

## 12. Prerequisite eligibility rules
A learner is eligible only if they have completed **all** of the offering's required prerequisite course ids (an empty set means everyone is eligible). Eligibility is checked at enrollment and **again at promotion**. Completed courses change only through the repository seam, never through an endpoint.

## 13. FIFO ordering (monotonic sequence)
Each waitlist entry gets `++_lastSequence` inside the lock. The number is never renumbered or reused, and order is defined solely by it (not by list position or timestamp). Removing entries leaves gaps, which is harmless; `position` in responses is the 1-based index in sequence order.

## 14. Ineligible learner handling (skip and retain)
An ineligible learner is rejected at enrollment and never queued. If a *queued* learner becomes ineligible, promotion **skips** them but **retains** their entry and original sequence. If they become eligible later they are promoted from their original position, ahead of anyone who joined after them.

## 15. Capacity and enrollment invariants
Held after every operation (asserted by a shared test helper): enrolled count <= capacity; no duplicate enrollment or waitlist records; no learner both enrolled and waitlisted; sequence numbers unique and ascending; ineligible learners never enrolled or promoted; failed requests leave state unchanged (validation precedes mutation).

## 16. Duplicate prevention and the no-queue-jumping rule
Duplicates are rejected by the service (409) and, as a backstop, by repository guards. **No queue-jumping:** a new request may take an open seat only if no eligible waitlisted learner is ahead of it. Enroll therefore runs promotion first; if an eligible waiter exists they receive the seat and the newcomer joins the back of the queue. A learner who dropped and re-enrolls is a new request and goes to the back if the course is full.

## 17. Concurrency and synchronization
One `lock` object in `CourseEnrollmentService` surrounds each complete operation (validate, mutate, promote), including `GetState`, so reads are consistent snapshots. The service, repository and `TimeProvider` are registered as **singletons**; a per-request instance would give each request its own lock and permit overbooking. The repository adds no lock, so locks never nest. A drop and its promotion happen in one critical section, so a concurrent enroll cannot take the freed seat.

This is an in-process monitor lock only. **No database transactions and no distributed locking are used or claimed.**

## 18. Persistence approach
In-memory dictionaries and lists, seeded at startup. State is lost on restart and is per-process. The singleton factory builds the seed, so each test host gets its own fresh store.

## 19. Error handling
Expected failures are results, not exceptions, mapped to the statuses in section 8. Request bodies are read manually so a missing, malformed or non-JSON body returns the same 400 error shape. Repository exceptions signal a violated invariant (a programming error, unreachable through the service); there is no global exception handler, so they would surface as a framework 500. *(From code reading; not covered by a test.)*

## 20. Key assumptions
- One offering, one term; prerequisites are a flat "all completed" check.
- Unknown learner on enroll or drop is 404; 422 is only for a known learner failing prerequisites.
- Waitlisted-only learners cannot drop; leaving the waitlist is out of scope.
- Completed courses change only via the test/seed seam.
- Ids are opaque strings; whitespace-padded ids are invalid.

## 21. Tradeoffs
- **One global lock:** simple and provably correct for one offering; limits throughput.
- **Silent promotion on enroll (accepted):** enrolling can first promote eligible waiters into open seats. `EnrollResult` does not report those promotions.
- **Skip-and-retain:** protects queue fairness but a permanently ineligible learner stays queued indefinitely.
- **Repository throws on violations** while the service returns results: keeps normal paths exception-free and makes bugs loud.
- **Seam on the concrete repository** keeps the service unable to change eligibility, at the cost of tests resolving the concrete type.

## 22. Known limitations
No persistence; single process only; the lock does not span instances; the offering and learners come from fixed seed data (no endpoints to create them); no capacity change; no leave-waitlist; no expiry or notification for retained ineligible entries; no authentication, so learner existence is observable via 404s; OpenAPI is Development-only.

## Flow diagrams

### Enroll
```mermaid
flowchart TD
    A([POST enrollments]) --> V{ids valid?}
    V -- no --> R400[400 InvalidRequest]
    V -- yes --> F{offering and learner exist?}
    F -- no --> R404[404 NotFound]
    F -- yes --> D{already enrolled or waitlisted?}
    D -- yes --> R409[409 Already...]
    D -- no --> E{all prerequisites completed?}
    E -- no --> R422[422 PrerequisiteNotMet<br/>never waitlisted]
    E -- yes --> P[promote eligible waiters<br/>into any open seat first]
    P --> S{seat still open?}
    S -- yes --> OK[201 Enrolled]
    S -- no --> W[add to back of waitlist<br/>next sequence number]
    W --> R202[202 Waitlisted + position]
```

### Drop and FIFO promotion (with skip-and-retain)
```mermaid
flowchart TD
    A([POST drops]) --> V{ids valid, offering and learner exist?}
    V -- no --> RE[400 or 404]
    V -- yes --> N{learner enrolled?}
    N -- no --> R404[404 NotEnrolled<br/>no state change]
    N -- yes --> RM[remove enrollment: one seat opens]
    RM --> L[walk waitlist in ascending sequence]
    L --> Q{next entry?}
    Q -- none --> NONE[seat stays open<br/>promoted = null]
    Q -- entry --> EL{eligible now?}
    EL -- no --> SK[skip, keep entry and sequence]
    SK --> Q
    EL -- yes --> PR[remove from waitlist, then enroll<br/>exactly one promotion]
    PR --> OK[200 Dropped + promotedLearnerId]
    NONE --> OK2[200 Dropped]
```

## Appendix: changes from `docs/PLAN.md`
| Area | PLAN.md | As built | Why |
|---|---|---|---|
| Routes | `POST /enrollments`, `DELETE /enrollments/{learnerId}`, `GET /course` | `POST .../enrollments`, `POST .../drops`, `GET .../enrollments`, `GET .../waitlist` under `/api/course-offerings/{offeringId}` | Prompt 6 contract took precedence (PLAN.md carries a "superseded" note) |
| Layout | `Domain/`, `Data/`, `Services/`, `RegistrationService` | `Models/`, `Repositories/`, `Contracts/`, `Endpoints/`, `Services/`, `CourseEnrollmentService` | Prompt 2/5 naming |
| Offering id | Single fixed offering, not addressed in routes | Offering id in every route; `OfferingNotFound` outcome (404) added | Prompt 6 routes and Prompt 5 required offering validation |
| Learner record | `LearnerRecord` | `Learner` (immutable, with `Name`) | Prompt 3 |
| Unknown learner on drop | Open TODO | `LearnerNotFound` (404) | Developer decision |
| Sequence counter | In the service lock | In the service (`_lastSequence`), not the repository | Single synchronization owner |
| Silent promotion on enroll | Noted as a tradeoff | Unchanged; documented in sections 21-22 | Developer decision |
| Test seam | `SetCompletedCourses` on the repository | On the concrete class only, plus `AddLearner`/`AddOffering` | Keeps it off the service-facing interface |
