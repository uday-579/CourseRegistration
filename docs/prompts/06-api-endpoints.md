# Prompt 6: Implement the Minimal API Endpoints

- Date/time: 12-21-2026 10:55 PM
- Tool/model: Claude Sonnet Medium
- Commit: 

## Prompt

````text
## PROMPT 6: Implement the Minimal API Endpoints

```text
Implement the REST endpoints. Preserve existing API conventions if a starter exists.

POST /api/course-offerings/{offeringId}/enrollments   body: LearnerId
POST /api/course-offerings/{offeringId}/drops         body: LearnerId
GET  /api/course-offerings/{offeringId}/enrollments
GET  /api/course-offerings/{offeringId}/waitlist      (FIFO order)

Suggested status mapping (state the final mapping in your answer):
- Enrolled: 201 (or 200)
- Waitlisted: 202 (or 200)
- Already enrolled / already waitlisted: 409
- Prerequisite not satisfied: 422
- Offering or learner not found: 404
- Invalid request (blank or malformed IDs): 400
- Drop success: 200, including whether a learner was promoted
- Drop when not enrolled: 409 or 404 (choose one and justify)

Requirements:
1. Request and response DTOs.
2. Validate incoming requests.
3. Meaningful HTTP status codes and a consistent error body.
4. Register services and repositories through DI as singletons.
5. Keep endpoints thin; business logic stays in the service.
6. Minimal OpenAPI only (no extra middleware, controllers, or authentication).

Provide sample requests and responses from actual runs. Build and run tests, and report actual results.
```
````

## Follow-up 1

````text
Keep the routes from Prompt 6. Do not rewrite docs/PLAN.md. Add a short note at the top: "Superseded in part by Prompt 6 routes", listing: POST /enrollments and DELETE /enrollments/{learnerId} replaced by POST /api/course-offerings/{offeringId}/enrollments and /drops; GET /course replaced by GET .../enrollments and GET .../waitlist. Add one line of reason each: the Prompt 6 contract takes precedence. Leave the rest of the file unchanged. Change no code. Then stop and wait for my next prompt.
````
