using CourseRegistration.Api.Contracts;
using CourseRegistration.Api.Models;
using CourseRegistration.Api.Repositories;
using CourseRegistration.Api.Services;
using Xunit;

namespace CourseRegistration.Tests.Support;

/// <summary>
/// Builds an isolated offering "off-1" (prerequisite CS101) with eligible learners e1..eN and
/// never-eligible learners x1..xM, and offers the shared invariant checks used by the scenario tests.
/// </summary>
public sealed class RegistrationHarness
{
    public const string OfferingId = "off-1";
    public const string Prerequisite = "CS101";

    private readonly HashSet<string> _neverEligible = new(StringComparer.Ordinal);

    public InMemoryCourseRepository Repo { get; } = new();
    public ICourseEnrollmentService Svc { get; }
    public int Capacity { get; }

    public RegistrationHarness(int capacity, int eligibleLearners = 12, int ineligibleLearners = 3)
    {
        Capacity = capacity;
        Repo.AddOffering(new CourseOffering(OfferingId, "CS201", capacity, [Prerequisite]));
        for (int i = 1; i <= eligibleLearners; i++)
            Repo.AddLearner(new Learner(E(i), $"Eligible {i}", [Prerequisite]));
        for (int i = 1; i <= ineligibleLearners; i++)
        {
            Repo.AddLearner(new Learner(X(i), $"Ineligible {i}", []));
            _neverEligible.Add(X(i));
        }
        Svc = new CourseEnrollmentService(Repo, TimeProvider.System);
    }

    public static string E(int i) => $"e{i}";
    public static string X(int i) => $"x{i}";

    public EnrollResult Enroll(string learner) => Svc.Enroll(OfferingId, learner);
    public DropResult Drop(string learner) => Svc.Drop(OfferingId, learner);
    public CourseState State => Svc.GetState(OfferingId)!;

    public IReadOnlyList<string> Enrolled => State.EnrolledLearnerIds;
    public IReadOnlyList<string> Waitlist => State.Waitlist.Select(w => w.LearnerId).ToList();

    public void MakeEligible(string learner)
    {
        Repo.SetCompletedCourses(learner, [Prerequisite]);
        _neverEligible.Remove(learner);
    }

    public void MakeIneligible(string learner) => Repo.SetCompletedCourses(learner, []);

    /// <summary>Enrolls e1..eCapacity so the offering is exactly full.</summary>
    public void FillCourse()
    {
        for (int i = 1; i <= Capacity; i++) Assert.Equal(EnrollOutcome.Enrolled, Enroll(E(i)).Outcome);
    }

    /// <summary>The one shared invariant check. Call it after every scenario.</summary>
    public void AssertInvariants()
    {
        var s = State;
        var waiting = s.Waitlist.Select(w => w.LearnerId).ToList();

        Assert.True(s.EnrolledLearnerIds.Count <= s.Capacity,
            $"Enrollment {s.EnrolledLearnerIds.Count} exceeds capacity {s.Capacity}.");
        Assert.Equal(s.EnrolledLearnerIds.Count, s.EnrolledLearnerIds.Distinct().Count());          // no duplicate enrollment
        Assert.Equal(waiting.Count, waiting.Distinct().Count());                                     // no duplicate waitlist record
        Assert.Empty(s.EnrolledLearnerIds.Intersect(waiting));                                        // never in both lists
        Assert.Equal(s.Waitlist.Count, s.Waitlist.Select(w => w.Sequence).Distinct().Count());       // unique sequences
        Assert.Equal(s.Waitlist.Select(w => w.Sequence).Order(), s.Waitlist.Select(w => w.Sequence)); // reported in FIFO order
        Assert.Empty(s.EnrolledLearnerIds.Intersect(_neverEligible));                                 // ineligible never enrolled
        Assert.Empty(waiting.Intersect(_neverEligible));                                              // ...and never waitlisted
    }

    /// <summary>Asserts that running <paramref name="action"/> leaves enrollments and the waitlist (with sequences) untouched.</summary>
    public void AssertStateUnchanged(Action action)
    {
        var before = State;
        action();
        var after = State;
        Assert.Equal(before.EnrolledLearnerIds, after.EnrolledLearnerIds);
        Assert.Equal(before.Waitlist, after.Waitlist);
    }
}
