# Prompt 2: Create the Solution and Project Structure

- Date/time: 12-21-2026
- Tool/model: Claude Sonnet Medium
- Commit: 

## Prompt

````text
## PROMPT 2: Create the Solution and Project Structure (STOP for approval)

```text
Implement the approved project structure.

First save the approved plan from the previous step, as I approved it, to docs/PLAN.md (short form). Confirm that your planned structure respects the existing starter project; preserve its interfaces and conventions.

If no starter project exists, create a .NET solution with:
1. src/CourseRegistration.Api (ASP.NET Core Minimal API, in-memory storage, dependency injection)
2. tests/CourseRegistration.Tests (xUnit)

Organize the API project into: Models, Contracts, Services, Repositories, Endpoints.

Make Program partial and accessible so tests can use WebApplicationFactory.

Create documentation placeholders: docs/DESIGN.md, docs/AI-USAGE.md (do not overwrite my existing table), docs/AI-REVIEW.md, docs/TEST-EVIDENCE.md, docs/LIMITATIONS.md. Create README.md (placeholder) and .gitignore (bin/, obj/, IDE files).

Do not introduce a database, frontend, authentication, messaging, or unrelated infrastructure.

Verification: run solution restore, build and test. Report the actual commands and results. Do not invent successful results.

Show the created folder structure and wait for approval before implementing domain functionality.
```
````

## Follow-up 1

````text
Answers to your notes:
1. Keep docs/PLAN.md as it is. It is the plan I approved, so no short version is needed.
2. Deleting UnitTest1.cs and the Hello World endpoint is fine. Keep appsettings*.json and launchSettings.json.
3. Leave the test package versions as generated.
4. If .gitignore (bin/, obj/, IDE files) or the README.md placeholder is missing, create it now. Change nothing else.

Structure approved. Do not start the domain models; wait for my next prompt.
````
