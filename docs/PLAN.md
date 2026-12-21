# Implementation Plan - Course Waitlist

> **Superseded in part by Prompt 6 routes.**
> - `POST /enrollments` and `DELETE /enrollments/{learnerId}` are replaced by `POST /api/course-offerings/{offeringId}/enrollments` and `POST /api/course-offerings/{offeringId}/drops`. Reason: the Prompt 6 contract takes precedence.
> - `GET /course` is replaced by `GET /api/course-offerings/{offeringId}/enrollments` and `GET /api/course-offerings/{offeringId}/waitlist`. Reason: the Prompt 6 contract takes precedence.

Source of truth: `assessment/REQUIREMENTS.md`, the assessment PDF, and `AGENTS.md`.
No starter project exists, so the `AGENTS.md` defaults apply: .NET 10, ASP.NET Core Minimal API, in-memory storage, xUnit.
No `RUBRIC.md` exists in the repo; none is assumed.

## Developer decisions (approved)

| # | Decision |
|---|---|
| 1 | **Unknown learner** returns **404 Not Found** with the standard error body. **422** is only for a *known* learner who fails the prerequisite rule. |
| 2 | **Status codes:** 201 Created for `Enrolled`, 202 Accepted for `Waitlisted`, with the status also in the response body. Rest unchanged: 400 invalid input, 404 unknown learner, 409 duplicate, 422 prerequisite failed. |
| 3 | **`GET /course`** stays as a read-only endpoint (capacity, enrolled list, waitlist in order). It is a verification aid, not a new feature. |
| 4 | **Drop returns 200** with the dropped learner and the promoted learner ID, or `null` if nobody was promoted. |

## Architecture

```
src/CourseRegistration.Api/
  Domain/     course, waitlist entry, learner record, result types
  Data/       IRegistrationRepository + InMemoryRegistrationRepository (no locks)
  Services/   RegistrationService (single lock owner)
  Program.cs  Minimal API endpoints, singleton DI, fictional seed data
tests/CourseRegistration.Tests/
  service tests (direct), API tests (WebApplicationFactory)
```

- **Course:** one fixed, seeded offering: `CourseId`, `Capacity`, `PrerequisiteCourseIds`.
- **Learner record:** `LearnerId` and completed course IDs. A learner is *known* if a record exists in the repository.
- **Enrollment:** set of learner IDs. **WaitlistEntry:** `LearnerId` and `Sequence` (`long`, monotonic).
- **Repository:** storage only, no rules, no locks. Includes the test/seed seam `SetCompletedCourses(learnerId, courses)`, which is never exposed by an endpoint.
- **Service:** owns all rules and the single `lock`.

## API contract

| Endpoint | Outcome | Status | Body |
|---|---|---|---|
| `POST /enrollments` `{learnerId}` | Enrolled | 201 | `status`, `message` |
| | Waitlisted | 202 | `status`, `message`, waitlist position |
| | InvalidRequest (blank id) | 400 | standard error body |
| | LearnerNotFound (unknown learner) | 404 | standard error body |
| | AlreadyEnrolled / AlreadyWaitlisted | 409 | standard error body |
| | PrerequisiteNotMet (known learner) | 422 | standard error body |
| `DELETE /enrollments/{learnerId}` | Dropped | 200 | `droppedLearnerId`, `promotedLearnerId` (or `null`), `message` |
| | InvalidRequest (blank id) | 400 | standard error body |
| | LearnerNotFound (unknown learner) | 404 | standard error body |
| | NotEnrolled (known learner who was never registered, already dropped, or is waitlisted-only; no state change) | 404 | standard error body |
| `GET /course` | read-only snapshot | 200 | capacity, enrolled list, waitlist in order |

Standard error body: `{ "status": "<Outcome>", "message": "<human-readable>" }`. The `status` field is the outcome name, so it is also present on success responses.

Developer decision: `DELETE` with an unknown learner ID returns `LearnerNotFound` (404). A known learner who is only waitlisted, never registered, or already dropped keeps `NotEnrolled` (404).

## Workflows (each runs entirely inside the single lock)

**Enroll(learnerId)**
1. Blank id: `InvalidRequest` (400).
2. Learner not in records: `LearnerNotFound` (404).
3. Already enrolled / already waitlisted: `AlreadyEnrolled` / `AlreadyWaitlisted` (409). No record is created.
4. Prerequisites not all completed: `PrerequisiteNotMet` (422). Never added to the waitlist.
5. Run promotion for any open seat (eligible waitlisted learners ahead of the new request are served first).
6. If a seat is still open, no eligible waitlisted learner exists: enroll (`Enrolled`, 201).
7. Otherwise add to the back of the waitlist with the next sequence number (`Waitlisted`, 202).

**Drop(learnerId)**
1. Blank id: `InvalidRequest` (400).
2. Learner not in records: `LearnerNotFound` (404), no state change.
3. Known learner not in the enrolled set (never registered, already dropped, or waitlisted-only): `NotEnrolled` (404), no state change.
4. Remove from enrolled, run `PromoteOne()`, return 200 with `droppedLearnerId` and `promotedLearnerId` (or `null`).

**Promotion:** re-check eligibility at promotion time. Promote exactly one learner per open seat. Walk the waitlist in `Sequence` order and promote the first eligible entry.

## FIFO and skipping

- `Sequence` is assigned inside the lock from a monotonic counter, never renumbered or reused.
- An ineligible entry is skipped for the current promotion only. It is **not removed and its sequence is unchanged**, so if it becomes eligible later it is promoted from its original position.
- A learner who dropped and re-enrolls is a new request (back of the queue if someone eligible is waiting).

## Concurrency

- One `lock` in `RegistrationService` around each complete operation (check, mutate, promote).
- Repository, service and lock are singletons. The repository adds no locks.
- No claim of database transactions or distributed locking.

## Test plan

Service tests:
- available capacity; full capacity -> waitlist once
- duplicate enroll and duplicate waitlist join create no second record
- unknown learner -> `LearnerNotFound`; known learner missing prerequisite -> `PrerequisiteNotMet`, including when the course is full
- FIFO promotion across 3+ waitlisted learners
- skip-and-retain, and later promotion from original position (eligibility changed via the repository seam)
- no queue-jumping: open seat with an eligible waitlisted learner ahead of a new request
- re-enroll after drop goes to the back of the queue
- drop: blank id, repeated drop, never-enrolled, waitlisted-only (no state change)
- exactly one promotion per open seat

API tests (`WebApplicationFactory`): status-code mapping (201/202/400/404/409/422/200), `status` in the body, drop response shape (`droppedLearnerId`, `promotedLearnerId` or `null`), `GET /course` shape and waitlist order.

Concurrency tests: parallel enrolls against small capacity (never exceeds capacity, no duplicates, unique sequence numbers); concurrent drops (exactly one promotion per seat).

## Documentation plan

`README.md` (setup, run, test commands), `docs/DESIGN.md`, `docs/AI-USAGE.md`, `docs/AI-REVIEW.md`, `docs/TEST-EVIDENCE.md` (real command output only), `docs/LIMITATIONS.md`. Prompts are saved by the developer in `docs/prompts/`. Where a developer decision is needed, leave `TODO: developer decision`.

## Risks and tradeoffs

- Referenced rubric file is not in the repo; no self-scoring against it.
- A waitlisted-only learner cannot leave the queue (out of scope); a permanently ineligible learner stays queued with no expiry.
- Single global lock limits throughput; correct for one offering.
- In-memory state is lost on restart; the lock does not span processes.
- `.gitignore` is empty and needs `bin/` and `obj/` before the first build.
- Seed data is fictional only (e.g. `CS101` prerequisite for `CS201`, capacity 2).
- Silent promotion on enroll (accepted tradeoff): before enrolling a new learner, Enroll first promotes eligible waitlisted learners into any open seat (the no-queue-jumping rule). Those promotions are a side effect that `EnrollResult` does not report. Decision: keep this behaviour and leave `EnrollResult` unchanged. To be carried into `DESIGN.md` and `LIMITATIONS.md` later.
