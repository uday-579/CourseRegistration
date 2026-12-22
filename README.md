# Course Registration - Course Waitlist

A small .NET 10 Minimal API for **one fictional course offering**. It handles enrollment, dropping and a FIFO waitlist with automatic promotion. The assessment asks for correct business rules, capacity that is never exceeded under concurrent requests, tests, and an honest record of AI use. Requirements: [assessment/REQUIREMENTS.md](assessment/REQUIREMENTS.md).

## Features

- Enroll a learner, or put them on the waitlist when the course is full.
- Reject a learner who has not completed every prerequisite (422). They are never waitlisted.
- Drop a learner; the first *eligible* waitlisted learner is promoted into the freed seat.
- Read-only views of the enrolled learners and the waitlist.
- In-memory storage; one service-level lock keeps capacity, the waitlist and promotion consistent under concurrency.

## Technology

.NET SDK **10.0.404** (verified with `dotnet --version`), C#, ASP.NET Core Minimal API (`net10.0`), in-memory storage, xUnit, `Microsoft.AspNetCore.Mvc.Testing` for API tests. No database, no frontend.

## Quick start (Windows PowerShell)

Prerequisite: the .NET 10 SDK. Run from the repository root. Commands and examples below were run in **Windows PowerShell 5.1**.

```powershell
dotnet restore CourseRegistration.slnx
dotnet build CourseRegistration.slnx --no-restore
dotnet test CourseRegistration.slnx --no-build
dotnet run --project src/CourseRegistration.Api
```

The API listens on **http://localhost:5068** in the Development environment (from `launchSettings.json`). The API has no page at `/` (it returns 404). Stop it with `Ctrl+C`.

OpenAPI is served as **JSON only** at `http://localhost:5068/openapi/v1.json`, in Development only. There is no Swagger or other UI page (`/swagger` and `/openapi` return 404). Test results and counts: [docs/TEST-EVIDENCE.md](docs/TEST-EVIDENCE.md).

## Running only the concurrency tests

```powershell
dotnet test CourseRegistration.slnx --no-build --filter "FullyQualifiedName~Concurren"
```

## Seed data (fictional)

Offering `offering-cs201` (course `CS201`), capacity **2**, prerequisite **`CS101`**.

| Learner | Completed courses | Eligible? |
|---|---|---|
| `learner-ava`, `learner-ben`, `learner-cara`, `learner-dev` | CS101 | Yes |
| `learner-eli` | none | No |
| `learner-fay` | ART100 only | No |

Data lives in memory and resets each time the API starts. Eligibility changes only through a seed/test seam in the repository, not through an endpoint.

## API

Base path `/api/course-offerings/{offeringId}`. POST bodies are `{"learnerId":"..."}`. Every error has the body `{"status":"...","message":"..."}`.

| Method and path | Success | Errors |
|---|---|---|
| `POST /enrollments` | 201 `Enrolled`; 202 `Waitlisted` (with `waitlistPosition`) | 400 invalid body; 404 unknown offering or learner; 409 already enrolled or already waitlisted; 422 prerequisite not met |
| `POST /drops` | 200 `Dropped` with `droppedLearnerId` and `promotedLearnerId` (or null) | 400; 404 unknown offering or learner, or learner not enrolled (a waitlisted-only learner gets `NotEnrolled`) |
| `GET /enrollments` | 200 capacity, enrolled count, learner ids | 404 unknown offering |
| `GET /waitlist` | 200 entries in order (`position`, `learnerId`, `sequence`) | 404 unknown offering |

Examples (`$base` is reused below; output is exactly what the running API returned on a fresh start):

```powershell
$base = 'http://localhost:5068/api/course-offerings/offering-cs201'
Invoke-RestMethod "$base/enrollments" | ConvertTo-Json -Depth 5
```
```json
{ "offeringId": "offering-cs201", "capacity": 2, "enrolledCount": 0, "learnerIds": [] }
```

```powershell
Invoke-RestMethod -Method Post -Uri "$base/enrollments" -ContentType 'application/json' -Body '{"learnerId":"learner-ava"}' | ConvertTo-Json
```
```json
{ "status": "Enrolled", "message": "Learner 'learner-ava' enrolled.", "offeringId": "offering-cs201", "learnerId": "learner-ava", "waitlistPosition": null }
```

`Invoke-RestMethod` does not show the HTTP status of a successful call, and in Windows PowerShell 5.1 it throws on 4xx. A 4xx body can be read like this (in PowerShell 7 use `Invoke-WebRequest ... -SkipHttpErrorCheck` instead):

```powershell
try { Invoke-RestMethod -Method Post -Uri "$base/enrollments" -ContentType 'application/json' -Body '{"learnerId":"learner-eli"}' }
catch {
  $resp = $_.Exception.Response
  "HTTP $([int]$resp.StatusCode)"
  (New-Object System.IO.StreamReader($resp.GetResponseStream())).ReadToEnd()
}
```
```text
HTTP 422
{"status":"PrerequisiteNotMet","message":"Learner 'learner-eli' has not completed all prerequisites."}
```

## Demo walkthrough

Restart the API first so the data is fresh. This helper prints the HTTP status and the raw body for every call, so it works for 2xx and 4xx alike:

```powershell
$base = 'http://localhost:5068/api/course-offerings/offering-cs201'
function Invoke-Api([string]$Method, [string]$Path, [string]$LearnerId) {
    $p = @{ Uri = "$base$Path"; Method = $Method; UseBasicParsing = $true }
    if ($LearnerId) { $p.Body = "{`"learnerId`":`"$LearnerId`"}"; $p.ContentType = 'application/json' }
    try { $r = Invoke-WebRequest @p; $code = [int]$r.StatusCode; $text = $r.Content }
    catch {
        $resp = $_.Exception.Response
        if (-not $resp) { throw }
        $code = [int]$resp.StatusCode
        $text = (New-Object System.IO.StreamReader($resp.GetResponseStream())).ReadToEnd()
    }
    "$Method $Path $LearnerId -> HTTP $code"; $text; ""
}
Invoke-Api POST /enrollments learner-ava    # 1. fill the course
Invoke-Api POST /enrollments learner-ben
Invoke-Api POST /enrollments learner-eli    # 2. ineligible: rejected, not waitlisted
Invoke-Api POST /enrollments learner-cara   # 3. waitlist eligible learners
Invoke-Api POST /enrollments learner-dev
Invoke-Api GET  /waitlist
Invoke-Api POST /drops learner-ava          # 4. drop; the first waiter is promoted
Invoke-Api GET  /enrollments
Invoke-Api GET  /waitlist
Invoke-Api POST /enrollments learner-ava    # 5. a dropped learner is a new request: back of the queue
Invoke-Api GET  /waitlist
Invoke-Api POST /drops learner-dev          # 6. waitlisted-only learner cannot "drop"
```

Real output (abridged to the status line and the key fields):

```text
POST /enrollments learner-ava  -> HTTP 201   status Enrolled
POST /enrollments learner-ben  -> HTTP 201   status Enrolled
POST /enrollments learner-eli  -> HTTP 422   {"status":"PrerequisiteNotMet","message":"Learner 'learner-eli' has not completed all prerequisites."}
POST /enrollments learner-cara -> HTTP 202   status Waitlisted, waitlistPosition 1
POST /enrollments learner-dev  -> HTTP 202   status Waitlisted, waitlistPosition 2
GET  /waitlist                 -> HTTP 200   position 1 learner-cara (sequence 1), position 2 learner-dev (sequence 2)   [eli is not listed]
POST /drops learner-ava        -> HTTP 200   {"status":"Dropped",...,"droppedLearnerId":"learner-ava","promotedLearnerId":"learner-cara"}
GET  /enrollments              -> HTTP 200   "learnerIds":["learner-ben","learner-cara"]
GET  /waitlist                 -> HTTP 200   position 1 learner-dev (sequence 2)
POST /enrollments learner-ava  -> HTTP 202   Waitlisted, waitlistPosition 2
GET  /waitlist                 -> HTTP 200   position 1 learner-dev (sequence 2), position 2 learner-ava (sequence 3)
POST /drops learner-dev        -> HTTP 404   {"status":"NotEnrolled","message":"Learner 'learner-dev' is not enrolled."}
```

**Skip-and-retain** (a queued learner who becomes ineligible is skipped at promotion but keeps their place) cannot be triggered through the API, because eligibility data changes only through the repository test seam. It is shown by named tests listed in [docs/TEST-EVIDENCE.md](docs/TEST-EVIDENCE.md).

## Behaviour and business assumptions

Full detail: [docs/DESIGN.md](docs/DESIGN.md).

- **Enrollment:** enrolled if a seat is free and nobody eligible is waiting; otherwise waitlisted at the back. An unknown offering or learner is 404.
- **Prerequisite rule:** the learner must have completed *all* prerequisites. It is checked at enrollment and again at promotion.
- **Ineligible learners:** rejected at enrollment (422) and never added to the waitlist.
- **Drop:** frees a seat and promotes exactly one learner per opened seat. Dropping a learner who is not enrolled returns 404 `NotEnrolled` and changes nothing.
- **FIFO promotion:** the waitlist is ordered by a monotonic sequence number assigned under the lock and never renumbered.
- **Skip and retain:** a waiting learner who is ineligible at promotion time is skipped, keeps their entry and position, and may be promoted later.
- **No queue-jumping:** a new enrollment cannot take an open seat while an eligible waitlisted learner is ahead of it.
- **Duplicates:** a learner cannot be enrolled twice, waitlisted twice, or both (409). A learner who dropped may enroll again as a new request.
- **Capacity** is never exceeded.

## Architecture and structure

Thin endpoints call one singleton service, which holds the only lock around each complete operation (check, change, promote). The repository is a lock-free singleton in-memory store. Models are immutable and validate themselves.

```text
src/CourseRegistration.Api/
  Endpoints/      HTTP mapping, no business rules
  Services/       CourseEnrollmentService (lock, eligibility, FIFO promotion)
  Repositories/   ICourseRepository, InMemoryCourseRepository, SeedData
  Models/         CourseOffering, Learner, Enrollment, WaitlistEntry, Guard
  Contracts/      service results and API request/response DTOs
tests/CourseRegistration.Tests/   Models, Repositories, Services, Scenarios, Endpoints, Support
docs/                             design, AI records, test evidence, limitations
assessment/                       requirements and the assessment PDF
```

`bin/` and `obj/` are ignored by `.gitignore`. No secrets or credentials are in the repository; `appsettings.json` contains only logging settings.

## Documentation

- [docs/DESIGN.md](docs/DESIGN.md) - design and workflows
- [docs/AI-USAGE.md](docs/AI-USAGE.md) - prompts, decisions and verification per step
- [docs/AI-REVIEW.md](docs/AI-REVIEW.md) - independent review and my response
- [docs/TEST-EVIDENCE.md](docs/TEST-EVIDENCE.md) - test runs, coverage and concurrency evidence
- [docs/LIMITATIONS.md](docs/LIMITATIONS.md) - known limitations
- [assessment/REQUIREMENTS.md](assessment/REQUIREMENTS.md) - the requirements

## AI use disclosure

AI (Claude Sonnet 5.5) wrote most of the code, tests and documents, one prompt at a time. An independent review was done in a separate tool (GitHub Copilot). Prompts, decisions and verification are in [docs/AI-USAGE.md](docs/AI-USAGE.md), the exact prompts are in [docs/prompts/](docs/prompts/), and the review is in [docs/AI-REVIEW.md](docs/AI-REVIEW.md).

## Known limitations

- Data is in memory and is lost on restart; there is no persistence.
- The lock works within one process only; there is no distributed locking.
- One offering with fixed seed data; no catalog, frontend, authentication or deployment.
- There is no way to leave the waitlist, and eligibility is read from a data snapshot.

Details and possible improvements: [docs/LIMITATIONS.md](docs/LIMITATIONS.md).
