namespace CourseRegistration.Api.Models;

/// <summary>A learner holding a seat in the offering.</summary>
public sealed class Enrollment
{
    public Enrollment(Guid id, string offeringId, string learnerId, DateTime enrolledAtUtc)
    {
        Id = Guard.NonEmpty(id, nameof(id));
        OfferingId = Guard.Id(offeringId, nameof(offeringId));
        LearnerId = Guard.Id(learnerId, nameof(learnerId));
        EnrolledAtUtc = Guard.Utc(enrolledAtUtc, nameof(enrolledAtUtc));
    }

    public Guid Id { get; }
    public string OfferingId { get; }
    public string LearnerId { get; }
    public DateTime EnrolledAtUtc { get; }
}
