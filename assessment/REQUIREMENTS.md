# Course Waitlist - Assessment Requirements

## 1. Objective
Complete one bounded course-registration feature with AI used as an engineering assistant.

Demonstrate:
- Clear task decomposition.
- Thoughtful review of AI-generated output.
- Independent verification.
- Reliable implementation of the scoped service feature.

This is not a complete course-registration platform.

## 2. Functional Requirements
Implement enrollment, dropping, and FIFO waitlist promotion for one course offering.

### Enrollment
- A learner can enroll only once.
- Enrollment succeeds when capacity is available and the learner satisfies the prerequisite rule.
- If the course is full, an eligible learner can join the waitlist.
- Duplicate enrollment requests must not create duplicate records.

### Dropping
- An enrolled learner can drop the course.
- Dropping opens a seat.
- The earliest eligible waitlisted learner must be promoted according to the documented eligibility policy.
- Invalid and repeated drops must return clear results.

### Waitlist
- Waitlist promotion must follow FIFO order among eligible learners.
- Ineligible learners must not be enrolled or promoted.
- Document whether an ineligible learner is skipped or retained in the queue.
- Apply the selected policy consistently.

## 3. Acceptance Criteria
1. Enrollment succeeds when capacity remains and prerequisites are satisfied.
2. When full, an eligible learner joins the waitlist once.
3. Duplicate enrollment requests do not create duplicate records.
4. Dropping an enrolled learner opens a seat and promotes the earliest eligible waitlisted learner.
5. Ineligible learners are not enrolled or promoted.
6. Invalid requests and duplicate drops return clear results without corrupting state.
7. Tests cover available capacity, full capacity, duplicate requests, FIFO promotion, prerequisite failure, and invalid or repeated drops.
8. If the starter uses concurrent requests, preserve its transaction or locking pattern and add a focused concurrency test where practical.
9. Use AI for at least one engineering activity and record prompts, relevant AI responses or summaries, accepted/edited/rejected suggestions, affected files or decisions, and verification evidence.

## 4. Scope Boundaries
- Implement only one offering's enrollment, drop, and waitlist-promotion functionality.
- Do not build a frontend.
- Do not build a course catalog.
- Do not implement payments or identity integrations.
- Do not implement multi-term registration.
- Do not add deployment infrastructure.
- Do not add a new database unless the starter project requires it.
- Do not implement separate greenfield, brownfield, and ambiguous scenarios.
- Do not build a configurable policy engine.

Use the supplied starter project. If no starter is supplied, use a minimal service or command-line prototype with an in-memory store.

## 5. Deliverables
- Runnable code.
- Focused automated tests.
- Design specification.
- AI prompt and usage record.
- Setup and run instructions.
- Test execution commands and evidence.
- Concise limitations and follow-up risks.

## 6. Candidate Expectations
- Understand the supplied project and its existing interfaces, persistence, and test conventions before implementing.
- State prerequisite and waitlist assumptions.
- Independently review and verify AI-generated suggestions.
- Do not include credentials, secrets, or unnecessary sensitive data in prompts.
- Prioritize correct capacity and queue behavior, focused tests, understandable changes, and independent review over feature count or extra infrastructure.
- Submit the implementation and all deliverables together.

## 7. Suggested Timebox
Suggested effort: 7-8 hours.