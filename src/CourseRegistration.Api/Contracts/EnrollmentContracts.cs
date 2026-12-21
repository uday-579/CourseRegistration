namespace CourseRegistration.Api.Contracts;

public enum EnrollOutcome
{
    Enrolled,
    Waitlisted,
    InvalidRequest,
    OfferingNotFound,
    LearnerNotFound,
    AlreadyEnrolled,
    AlreadyWaitlisted,
    PrerequisiteNotMet
}

public enum DropOutcome
{
    Dropped,
    InvalidRequest,
    OfferingNotFound,
    LearnerNotFound,
    NotEnrolled
}

/// <param name="WaitlistPosition">1-based position when the outcome is <see cref="EnrollOutcome.Waitlisted"/>, otherwise null.</param>
public sealed record EnrollResult(EnrollOutcome Outcome, string Message, int? WaitlistPosition = null)
{
    public bool IsSuccess => Outcome is EnrollOutcome.Enrolled or EnrollOutcome.Waitlisted;
}

/// <param name="DroppedLearnerId">The learner who dropped; null unless the outcome is <see cref="DropOutcome.Dropped"/>.</param>
/// <param name="PromotedLearnerId">The waitlisted learner promoted into the freed seat, or null if nobody was promoted.</param>
public sealed record DropResult(DropOutcome Outcome, string Message, string? DroppedLearnerId = null, string? PromotedLearnerId = null)
{
    public bool IsSuccess => Outcome == DropOutcome.Dropped;
}

public sealed record WaitlistItem(string LearnerId, long Sequence);

/// <summary>Consistent point-in-time snapshot of the offering's registration state.</summary>
public sealed record CourseState(
    string OfferingId,
    string CourseCode,
    int Capacity,
    IReadOnlyList<string> EnrolledLearnerIds,
    IReadOnlyList<WaitlistItem> Waitlist);
