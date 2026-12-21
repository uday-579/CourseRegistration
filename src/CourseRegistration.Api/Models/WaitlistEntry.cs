namespace CourseRegistration.Api.Models;

/// <summary>
/// A learner's place in the waitlist. Order is defined solely by <see cref="Sequence"/>, which the
/// service assigns from a monotonic counter inside its lock; it is never renumbered or reused.
/// </summary>
public sealed class WaitlistEntry
{
    public WaitlistEntry(Guid id, string offeringId, string learnerId, long sequence, DateTime addedAtUtc)
    {
        Id = Guard.NonEmpty(id, nameof(id));
        OfferingId = Guard.Id(offeringId, nameof(offeringId));
        LearnerId = Guard.Id(learnerId, nameof(learnerId));
        if (sequence <= 0)
            throw new ArgumentOutOfRangeException(nameof(sequence), sequence, "Sequence must be greater than zero.");
        Sequence = sequence;
        AddedAtUtc = Guard.Utc(addedAtUtc, nameof(addedAtUtc));
    }

    public Guid Id { get; }
    public string OfferingId { get; }
    public string LearnerId { get; }
    public long Sequence { get; }
    public DateTime AddedAtUtc { get; }
}
