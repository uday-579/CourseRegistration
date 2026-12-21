# Prompt 3: Implement Domain Models

- Date/time: 12-21-2026 10:06 PM
- Tool/model: Claude Sonnet Medium
- Commit: 

## Prompt

````text
## PROMPT 3: Implement Domain Models

```text
Implement the domain models required for the Course Waitlist feature. First inspect the existing code and preserve existing conventions.

Implement only what the assessment needs:

CourseOffering: Id, CourseName or CourseCode, Capacity, RequiredPrerequisiteCourseIds. Rules: capacity > 0; valid identifier.
Learner: Id, Name, CompletedCourseIds. Rules: valid identifier.
Enrollment: Id, OfferingId, LearnerId, EnrolledAtUtc.
WaitlistEntry: Id, OfferingId, LearnerId, Sequence (monotonic long assigned inside the lock and never renumbered), AddedAtUtc.

Design requirements:
1. Appropriate types and validation.
2. UTC timestamps.
3. Prevent invalid domain states where practical.
4. No unnecessary properties or unrelated domain functionality.
5. Proportionate to this assessment.

Explain the purpose of each model and its validation rules. Create focused unit tests for domain validation. Build and test, and report the actual results.
```
````

## Follow-up 1

None
