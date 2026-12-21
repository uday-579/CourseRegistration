using CourseRegistration.Api.Models;

namespace CourseRegistration.Api.Repositories;

/// <summary>
/// Storage abstraction for the single offering's registration state. It holds data and enforces
/// structural integrity only; business rules (capacity, eligibility, promotion) live in the service.
/// Not thread-safe by design: the service owns the one lock around each complete operation.
/// </summary>
public interface ICourseRepository
{
    CourseOffering? GetOffering(string offeringId);
    Learner? GetLearner(string learnerId);

    /// <summary>Snapshot of enrollments for the offering.</summary>
    IReadOnlyList<Enrollment> GetEnrollments(string offeringId);

    /// <summary>Snapshot of waitlist entries for the offering, ordered by ascending <see cref="WaitlistEntry.Sequence"/>.</summary>
    IReadOnlyList<WaitlistEntry> GetWaitlist(string offeringId);

    bool IsEnrolled(string offeringId, string learnerId);
    bool IsWaitlisted(string offeringId, string learnerId);

    /// <exception cref="InvalidOperationException">Unknown offering or learner, learner already enrolled or waitlisted.</exception>
    void AddEnrollment(Enrollment enrollment);

    /// <returns>true if a record was removed; false if there was none (state unchanged).</returns>
    bool RemoveEnrollment(string offeringId, string learnerId);

    /// <exception cref="InvalidOperationException">Unknown offering or learner, learner already enrolled or waitlisted, or duplicate sequence.</exception>
    void AddWaitlistEntry(WaitlistEntry entry);

    /// <returns>true if a record was removed; false if there was none (state unchanged).</returns>
    bool RemoveWaitlistEntry(string offeringId, string learnerId);
}
