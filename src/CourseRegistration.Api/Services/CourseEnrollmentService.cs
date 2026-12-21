using CourseRegistration.Api.Contracts;
using CourseRegistration.Api.Models;
using CourseRegistration.Api.Repositories;

namespace CourseRegistration.Api.Services;

/// <summary>
/// Owns all enrollment, drop and waitlist-promotion rules and the ONE lock that makes each complete
/// operation (validate, mutate, promote) atomic. Must be a singleton together with the repository;
/// a per-request instance would give each request its own lock and allow overbooking.
/// The repository adds no locks, so there is no lock nesting.
/// </summary>
public sealed class CourseEnrollmentService : ICourseEnrollmentService
{
    private readonly object _gate = new();
    private readonly ICourseRepository _repo;
    private readonly TimeProvider _time;
    private long _lastSequence; // monotonic; only touched inside _gate; never renumbered or reused

    public CourseEnrollmentService(ICourseRepository repo, TimeProvider time)
    {
        _repo = repo;
        _time = time;
    }

    public EnrollResult Enroll(string? offeringId, string? learnerId)
    {
        if (!IsValidId(offeringId) || !IsValidId(learnerId))
            return new(EnrollOutcome.InvalidRequest, "Offering id and learner id are required and must not have leading or trailing whitespace.");

        lock (_gate)
        {
            // ---- Validate everything first; nothing below mutates until all checks pass. ----
            var offering = _repo.GetOffering(offeringId!);
            if (offering is null)
                return new(EnrollOutcome.OfferingNotFound, $"Offering '{offeringId}' does not exist.");

            var learner = _repo.GetLearner(learnerId!);
            if (learner is null)
                return new(EnrollOutcome.LearnerNotFound, $"Learner '{learnerId}' does not exist.");

            if (_repo.IsEnrolled(offering.Id, learner.Id))
                return new(EnrollOutcome.AlreadyEnrolled, $"Learner '{learner.Id}' is already enrolled.");
            if (_repo.IsWaitlisted(offering.Id, learner.Id))
                return new(EnrollOutcome.AlreadyWaitlisted, $"Learner '{learner.Id}' is already on the waitlist.");

            if (!IsEligible(offering, learner))
                return new(EnrollOutcome.PrerequisiteNotMet, $"Learner '{learner.Id}' has not completed all prerequisites.");

            // ---- No queue-jumping: give any open seat to eligible waitlisted learners first. ----
            while (OpenSeats(offering) > 0 && PromoteOne(offering) is not null) { }

            // If a seat is still open here, no eligible waitlisted learner exists, so enrolling cannot jump anyone.
            if (OpenSeats(offering) > 0)
            {
                _repo.AddEnrollment(NewEnrollment(offering.Id, learner.Id));
                return new(EnrollOutcome.Enrolled, $"Learner '{learner.Id}' enrolled.");
            }

            var entry = new WaitlistEntry(Guid.NewGuid(), offering.Id, learner.Id, ++_lastSequence, Now());
            _repo.AddWaitlistEntry(entry);
            var position = _repo.GetWaitlist(offering.Id).Count; // new entry has the highest sequence, so it is last
            return new(EnrollOutcome.Waitlisted, $"Course is full; learner '{learner.Id}' is at waitlist position {position}.", position);
        }
    }

    public DropResult Drop(string? offeringId, string? learnerId)
    {
        if (!IsValidId(offeringId) || !IsValidId(learnerId))
            return new(DropOutcome.InvalidRequest, "Offering id and learner id are required and must not have leading or trailing whitespace.");

        lock (_gate)
        {
            var offering = _repo.GetOffering(offeringId!);
            if (offering is null)
                return new(DropOutcome.OfferingNotFound, $"Offering '{offeringId}' does not exist.");

            if (_repo.GetLearner(learnerId!) is null)
                return new(DropOutcome.LearnerNotFound, $"Learner '{learnerId}' does not exist.");

            // Known learner who was never registered, is waitlisted-only, or already dropped: no state change.
            if (!_repo.IsEnrolled(offering.Id, learnerId!))
                return new(DropOutcome.NotEnrolled, $"Learner '{learnerId}' is not enrolled.");

            _repo.RemoveEnrollment(offering.Id, learnerId!);
            var promoted = PromoteOne(offering);

            return new(DropOutcome.Dropped,
                promoted is null
                    ? $"Learner '{learnerId}' dropped; the seat is open."
                    : $"Learner '{learnerId}' dropped; learner '{promoted}' was promoted from the waitlist.",
                DroppedLearnerId: learnerId,
                PromotedLearnerId: promoted);
        }
    }

    public CourseState? GetState(string? offeringId)
    {
        if (!IsValidId(offeringId)) return null;
        lock (_gate)
        {
            var offering = _repo.GetOffering(offeringId!);
            if (offering is null) return null;
            return new CourseState(
                offering.Id,
                offering.CourseCode,
                offering.Capacity,
                _repo.GetEnrollments(offering.Id).Select(e => e.LearnerId).ToList(),
                _repo.GetWaitlist(offering.Id).Select(w => new WaitlistItem(w.LearnerId, w.Sequence)).ToList());
        }
    }

    // ---- Private helpers: all are called only while _gate is held. ----

    /// <summary>
    /// Promotes at most one learner into one open seat. Walks the waitlist in ascending sequence, re-checks
    /// eligibility NOW, skips (but keeps, with unchanged sequence) anyone ineligible, and promotes the first
    /// eligible entry. Returns the promoted learner id, or null (seat stays open) if there is no seat or no
    /// eligible entry.
    /// </summary>
    private string? PromoteOne(CourseOffering offering)
    {
        if (OpenSeats(offering) <= 0) return null;

        foreach (var entry in _repo.GetWaitlist(offering.Id)) // snapshot in sequence order, safe to mutate repo inside
        {
            var learner = _repo.GetLearner(entry.LearnerId);
            if (learner is null || !IsEligible(offering, learner)) continue; // skip, retain entry and position

            _repo.RemoveWaitlistEntry(offering.Id, entry.LearnerId);          // never in both lists: remove first,
            _repo.AddEnrollment(NewEnrollment(offering.Id, entry.LearnerId)); // then enroll
            return entry.LearnerId;
        }
        return null;
    }

    private int OpenSeats(CourseOffering offering) => offering.Capacity - _repo.GetEnrollments(offering.Id).Count;

    private static bool IsEligible(CourseOffering offering, Learner learner) =>
        offering.RequiredPrerequisiteCourseIds.All(learner.CompletedCourseIds.Contains);

    private Enrollment NewEnrollment(string offeringId, string learnerId) =>
        new(Guid.NewGuid(), offeringId, learnerId, Now());

    private DateTime Now() => _time.GetUtcNow().UtcDateTime;

    private static bool IsValidId(string? id) => !string.IsNullOrWhiteSpace(id) && id == id.Trim();
}
