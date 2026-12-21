using CourseRegistration.Api.Models;

namespace CourseRegistration.Api.Repositories;

/// <summary>
/// In-memory implementation. Deliberately has NO locks: <c>RegistrationService</c> serializes every
/// complete operation (check, mutate, promote) under one lock, and a second lock here could only
/// add deadlock risk without adding safety. Registered as a singleton so all requests share one store.
/// </summary>
public sealed class InMemoryCourseRepository : ICourseRepository
{
    private readonly Dictionary<string, CourseOffering> _offerings = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Learner> _learners = new(StringComparer.Ordinal);
    private readonly List<Enrollment> _enrollments = new();
    private readonly List<WaitlistEntry> _waitlist = new();

    public CourseOffering? GetOffering(string offeringId) =>
        _offerings.GetValueOrDefault(offeringId);

    public Learner? GetLearner(string learnerId) =>
        _learners.GetValueOrDefault(learnerId);

    public IReadOnlyList<Enrollment> GetEnrollments(string offeringId) =>
        _enrollments.Where(e => e.OfferingId == offeringId).ToList();

    public IReadOnlyList<WaitlistEntry> GetWaitlist(string offeringId) =>
        _waitlist.Where(w => w.OfferingId == offeringId).OrderBy(w => w.Sequence).ToList();

    public bool IsEnrolled(string offeringId, string learnerId) =>
        _enrollments.Any(e => e.OfferingId == offeringId && e.LearnerId == learnerId);

    public bool IsWaitlisted(string offeringId, string learnerId) =>
        _waitlist.Any(w => w.OfferingId == offeringId && w.LearnerId == learnerId);

    public void AddEnrollment(Enrollment enrollment)
    {
        ArgumentNullException.ThrowIfNull(enrollment);
        RequireKnown(enrollment.OfferingId, enrollment.LearnerId);
        if (IsEnrolled(enrollment.OfferingId, enrollment.LearnerId))
            throw new InvalidOperationException($"Learner '{enrollment.LearnerId}' is already enrolled.");
        if (IsWaitlisted(enrollment.OfferingId, enrollment.LearnerId))
            throw new InvalidOperationException($"Learner '{enrollment.LearnerId}' is waitlisted; remove the waitlist entry first.");
        _enrollments.Add(enrollment);
    }

    public bool RemoveEnrollment(string offeringId, string learnerId) =>
        _enrollments.RemoveAll(e => e.OfferingId == offeringId && e.LearnerId == learnerId) > 0;

    public void AddWaitlistEntry(WaitlistEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        RequireKnown(entry.OfferingId, entry.LearnerId);
        if (IsEnrolled(entry.OfferingId, entry.LearnerId))
            throw new InvalidOperationException($"Learner '{entry.LearnerId}' is already enrolled.");
        if (IsWaitlisted(entry.OfferingId, entry.LearnerId))
            throw new InvalidOperationException($"Learner '{entry.LearnerId}' is already waitlisted.");
        if (_waitlist.Any(w => w.OfferingId == entry.OfferingId && w.Sequence == entry.Sequence))
            throw new InvalidOperationException($"Waitlist sequence {entry.Sequence} is already used.");
        _waitlist.Add(entry);
    }

    public bool RemoveWaitlistEntry(string offeringId, string learnerId) =>
        _waitlist.RemoveAll(w => w.OfferingId == offeringId && w.LearnerId == learnerId) > 0;

    // ---- Seeding / test seam (concrete type only; not on ICourseRepository, not exposed by any endpoint) ----

    public void AddOffering(CourseOffering offering)
    {
        ArgumentNullException.ThrowIfNull(offering);
        if (!_offerings.TryAdd(offering.Id, offering))
            throw new InvalidOperationException($"Offering '{offering.Id}' already exists.");
    }

    public void AddLearner(Learner learner)
    {
        ArgumentNullException.ThrowIfNull(learner);
        if (!_learners.TryAdd(learner.Id, learner))
            throw new InvalidOperationException($"Learner '{learner.Id}' already exists.");
    }

    /// <summary>Replaces a learner's completed courses (Learner is immutable, so a new instance is stored).</summary>
    public void SetCompletedCourses(string learnerId, IEnumerable<string> completedCourseIds)
    {
        var existing = GetLearner(learnerId)
            ?? throw new InvalidOperationException($"Learner '{learnerId}' does not exist.");
        _learners[learnerId] = new Learner(existing.Id, existing.Name, completedCourseIds);
    }

    private void RequireKnown(string offeringId, string learnerId)
    {
        if (!_offerings.ContainsKey(offeringId))
            throw new InvalidOperationException($"Offering '{offeringId}' does not exist.");
        if (!_learners.ContainsKey(learnerId))
            throw new InvalidOperationException($"Learner '{learnerId}' does not exist.");
    }
}
