using CourseRegistration.Api.Contracts;
using CourseRegistration.Api.Repositories;
using CourseRegistration.Api.Services;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace CourseRegistration.Tests.Services;

// Seed: offering CS201, capacity 2, prerequisite CS101.
// Eligible: ava, ben, cara, dev. Ineligible: eli (nothing completed), fay (only ART100).
public class CourseEnrollmentServiceTests
{
    private const string Off = SeedData.OfferingId;
    private readonly InMemoryCourseRepository _repo = SeedData.CreateSeededRepository();
    private readonly CourseEnrollmentService _svc;

    public CourseEnrollmentServiceTests() => _svc = new CourseEnrollmentService(_repo, TimeProvider.System);

    private CourseState State() => _svc.GetState(Off)!;
    private EnrollResult Enroll(string learner) => _svc.Enroll(Off, learner);
    private void Fill() { Enroll("learner-ava"); Enroll("learner-ben"); }

    // ---- Enrollment: capacity ----
    [Fact]
    public void Enroll_SeatFreeAndEligible_Enrolled()
    {
        var r = Enroll("learner-ava");
        Assert.Equal(EnrollOutcome.Enrolled, r.Outcome);
        Assert.Equal(["learner-ava"], State().EnrolledLearnerIds);
    }

    [Fact]
    public void Enroll_ToExactCapacity_ThenFull_JoinsWaitlistAtPosition1()
    {
        Fill();
        var r = Enroll("learner-cara");
        Assert.Equal(EnrollOutcome.Waitlisted, r.Outcome);
        Assert.Equal(1, r.WaitlistPosition);
        Assert.Equal(2, State().EnrolledLearnerIds.Count);
        Assert.Equal(["learner-cara"], State().Waitlist.Select(w => w.LearnerId));
    }

    [Fact]
    public void Enroll_WhenFull_SecondWaitlistedLearnerGetsPosition2()
    {
        Fill();
        Enroll("learner-cara");
        Assert.Equal(2, Enroll("learner-dev").WaitlistPosition);
    }

    // ---- Duplicates ----
    [Fact]
    public void Enroll_Duplicate_AlreadyEnrolled_NoSecondRecord()
    {
        Enroll("learner-ava");
        Assert.Equal(EnrollOutcome.AlreadyEnrolled, Enroll("learner-ava").Outcome);
        Assert.Single(State().EnrolledLearnerIds);
    }

    [Fact]
    public void Enroll_DuplicateWhileWaitlisted_AlreadyWaitlisted_NoSecondEntry_SequenceUnchanged()
    {
        Fill();
        Enroll("learner-cara");
        var seq = State().Waitlist[0].Sequence;
        Assert.Equal(EnrollOutcome.AlreadyWaitlisted, Enroll("learner-cara").Outcome);
        Assert.Single(State().Waitlist);
        Assert.Equal(seq, State().Waitlist[0].Sequence);
    }

    // ---- Prerequisites ----
    [Theory]
    [InlineData("learner-eli")] // nothing completed
    [InlineData("learner-fay")] // completed an unrelated course only
    public void Enroll_PrerequisiteMissing_Rejected_NotEnrolledNotWaitlisted(string learner)
    {
        Assert.Equal(EnrollOutcome.PrerequisiteNotMet, Enroll(learner).Outcome);
        Assert.Empty(State().EnrolledLearnerIds);
        Assert.Empty(State().Waitlist);
    }

    [Fact]
    public void Enroll_PrerequisiteMissing_Rejected_EvenWhenCourseIsFull()
    {
        Fill();
        Assert.Equal(EnrollOutcome.PrerequisiteNotMet, Enroll("learner-eli").Outcome);
        Assert.Empty(State().Waitlist);
    }

    // ---- Invalid requests ----
    [Theory]
    [InlineData(null, "learner-ava")]
    [InlineData("", "learner-ava")]
    [InlineData(Off, null)]
    [InlineData(Off, " ")]
    [InlineData(Off, " learner-ava")]
    public void Enroll_InvalidIds_InvalidRequest_NoStateChange(string? off, string? learner)
    {
        Assert.Equal(EnrollOutcome.InvalidRequest, _svc.Enroll(off, learner).Outcome);
        Assert.Empty(State().EnrolledLearnerIds);
    }

    [Fact]
    public void Enroll_UnknownOffering_OfferingNotFound() =>
        Assert.Equal(EnrollOutcome.OfferingNotFound, _svc.Enroll("nope", "learner-ava").Outcome);

    [Fact]
    public void Enroll_UnknownLearner_LearnerNotFound_NoStateChange()
    {
        Assert.Equal(EnrollOutcome.LearnerNotFound, Enroll("ghost").Outcome);
        Assert.Empty(State().EnrolledLearnerIds);
        Assert.Empty(State().Waitlist);
    }

    // ---- Drop and FIFO promotion ----
    [Fact]
    public void Drop_PromotesEarliestEligibleWaitlisted_Fifo()
    {
        Fill();
        Enroll("learner-cara");
        Enroll("learner-dev");

        var r = _svc.Drop(Off, "learner-ava");

        Assert.Equal(DropOutcome.Dropped, r.Outcome);
        Assert.Equal("learner-ava", r.DroppedLearnerId);
        Assert.Equal("learner-cara", r.PromotedLearnerId);
        Assert.Equal(["learner-ben", "learner-cara"], State().EnrolledLearnerIds.Order());
        Assert.Equal(["learner-dev"], State().Waitlist.Select(w => w.LearnerId));
    }

    [Fact]
    public void Drop_EmptyWaitlist_OpensSeat_PromotedIsNull_NewLearnerCanTakeIt()
    {
        Fill();
        var r = _svc.Drop(Off, "learner-ava");
        Assert.True(r.IsSuccess);
        Assert.Null(r.PromotedLearnerId);
        Assert.Equal(EnrollOutcome.Enrolled, Enroll("learner-cara").Outcome);
    }

    [Fact]
    public void Drop_PromotesOnlyOneLearnerPerOpenedSeat()
    {
        Fill();
        Enroll("learner-cara");
        Enroll("learner-dev");
        _svc.Drop(Off, "learner-ava");
        Assert.Equal(2, State().EnrolledLearnerIds.Count);
        Assert.Single(State().Waitlist);
    }

    [Fact]
    public void Drop_Repeated_NotEnrolled_NoSecondPromotion()
    {
        Fill();
        Enroll("learner-cara");
        Enroll("learner-dev");
        _svc.Drop(Off, "learner-ava");
        var again = _svc.Drop(Off, "learner-ava");

        Assert.Equal(DropOutcome.NotEnrolled, again.Outcome);
        Assert.Null(again.PromotedLearnerId);
        Assert.Equal(["learner-dev"], State().Waitlist.Select(w => w.LearnerId));
        Assert.Equal(2, State().EnrolledLearnerIds.Count);
    }

    [Theory]
    [InlineData("learner-cara")] // waitlisted only
    [InlineData("learner-dev")]  // known learner, never registered
    public void Drop_NotEnrolled_NoStateChange(string learner)
    {
        Fill();
        Enroll("learner-cara");
        var before = State();

        Assert.Equal(DropOutcome.NotEnrolled, _svc.Drop(Off, learner).Outcome);

        var after = State();
        Assert.Equal(before.EnrolledLearnerIds, after.EnrolledLearnerIds);
        Assert.Equal(before.Waitlist, after.Waitlist);
    }

    [Fact]
    public void Drop_UnknownLearner_LearnerNotFound_NoStateChange()
    {
        Fill();
        Enroll("learner-cara");
        var before = State();

        var r = _svc.Drop(Off, "ghost");

        Assert.Equal(DropOutcome.LearnerNotFound, r.Outcome);
        Assert.False(r.IsSuccess);
        Assert.Null(r.DroppedLearnerId);
        Assert.Null(r.PromotedLearnerId);
        Assert.Equal(before.EnrolledLearnerIds, State().EnrolledLearnerIds);
        Assert.Equal(before.Waitlist, State().Waitlist);
    }

    [Fact]
    public void Drop_KnownLearnerAlreadyDropped_StillNotEnrolled_NotLearnerNotFound()
    {
        Enroll("learner-ava");
        _svc.Drop(Off, "learner-ava");
        Assert.Equal(DropOutcome.NotEnrolled, _svc.Drop(Off, "learner-ava").Outcome);
    }

    [Theory]
    [InlineData(null, "learner-ava")]
    [InlineData(Off, "  ")]
    public void Drop_InvalidIds_InvalidRequest(string? off, string? learner) =>
        Assert.Equal(DropOutcome.InvalidRequest, _svc.Drop(off, learner).Outcome);

    [Fact]
    public void Drop_UnknownOffering_OfferingNotFound() =>
        Assert.Equal(DropOutcome.OfferingNotFound, _svc.Drop("nope", "learner-ava").Outcome);

    // ---- Skip-and-retain ----
    [Fact]
    public void Promote_SkipsIneligibleHead_RetainsItsPositionAndSequence_PromotesNext()
    {
        Fill();
        Enroll("learner-cara");  // seq a
        Enroll("learner-dev");   // seq b
        var caraSeq = State().Waitlist[0].Sequence;
        _repo.SetCompletedCourses("learner-cara", []); // cara loses eligibility while queued

        var r = _svc.Drop(Off, "learner-ava");

        Assert.Equal("learner-dev", r.PromotedLearnerId);
        Assert.DoesNotContain("learner-cara", State().EnrolledLearnerIds);
        var kept = Assert.Single(State().Waitlist);
        Assert.Equal("learner-cara", kept.LearnerId);
        Assert.Equal(caraSeq, kept.Sequence);
    }

    [Fact]
    public void Promote_AllWaitlistedIneligible_SeatStaysOpen_EntriesRetained()
    {
        Fill();
        Enroll("learner-cara");
        _repo.SetCompletedCourses("learner-cara", []);

        var r = _svc.Drop(Off, "learner-ava");

        Assert.Null(r.PromotedLearnerId);
        Assert.Single(State().EnrolledLearnerIds);
        Assert.Single(State().Waitlist);
    }

    [Fact]
    public void Promote_LearnerRegainsEligibility_PromotedFromOriginalPositionAheadOfLaterEntries()
    {
        Fill();
        Enroll("learner-cara");
        Enroll("learner-dev");
        _repo.SetCompletedCourses("learner-cara", []);
        _svc.Drop(Off, "learner-ava");                       // dev promoted, cara retained
        Enroll("learner-ava");                                // ava re-enrols: course full again? ben+dev -> full, so ava waitlists behind cara
        Assert.Equal(["learner-cara", "learner-ava"], State().Waitlist.Select(w => w.LearnerId));

        _repo.SetCompletedCourses("learner-cara", ["CS101"]); // cara eligible again
        var r = _svc.Drop(Off, "learner-ben");

        Assert.Equal("learner-cara", r.PromotedLearnerId);    // earlier sequence wins over ava
    }

    // ---- No queue-jumping ----
    [Fact]
    public void Enroll_OpenSeatWithEligibleWaitlistedAhead_NewLearnerJoinsBack_WaitlistedLearnerGetsSeat()
    {
        Fill();
        Enroll("learner-cara");
        _repo.SetCompletedCourses("learner-cara", []);
        _svc.Drop(Off, "learner-ava");                         // seat open, cara skipped and retained
        _repo.SetCompletedCourses("learner-cara", ["CS101"]);  // cara eligible again, seat still open

        var r = Enroll("learner-dev");

        // Promotion runs first: cara takes the open seat; the seat is then taken, so dev must wait.
        Assert.Equal(EnrollOutcome.Waitlisted, r.Outcome);
        Assert.Contains("learner-cara", State().EnrolledLearnerIds);
        Assert.Equal(["learner-dev"], State().Waitlist.Select(w => w.LearnerId));
    }

    [Fact]
    public void Enroll_OpenSeatAndOnlyIneligibleWaitlisted_NewEligibleLearnerTakesSeat()
    {
        Fill();
        Enroll("learner-cara");
        _repo.SetCompletedCourses("learner-cara", []);
        _svc.Drop(Off, "learner-ava");

        Assert.Equal(EnrollOutcome.Enrolled, Enroll("learner-dev").Outcome);
        Assert.Equal(["learner-cara"], State().Waitlist.Select(w => w.LearnerId)); // retained
    }

    [Fact]
    public void Reenroll_AfterDrop_IsNewRequest_GoesToBackOfQueueWhenFull()
    {
        Fill();
        Enroll("learner-cara");
        _svc.Drop(Off, "learner-ava");                         // cara promoted; full again
        var r = Enroll("learner-ava");
        Assert.Equal(EnrollOutcome.Waitlisted, r.Outcome);
        Assert.Equal(1, r.WaitlistPosition);
    }

    // ---- Invariants and sequences ----
    [Fact]
    public void Sequences_AreStrictlyIncreasing_AndNeverReusedAfterRemoval()
    {
        Fill();
        Enroll("learner-cara");
        Enroll("learner-dev");
        var s1 = State().Waitlist.Select(w => w.Sequence).ToList();
        _svc.Drop(Off, "learner-ava");           // cara leaves the queue
        _svc.Drop(Off, "learner-ben");           // dev leaves the queue
        Enroll("learner-ava");                   // seats: cara, dev -> full -> ava waitlisted
        var s2 = State().Waitlist.Select(w => w.Sequence).ToList();

        Assert.True(s1[0] < s1[1]);
        Assert.True(s2.Single() > s1.Max());
    }

    [Fact]
    public void NoLearnerIsEverBothEnrolledAndWaitlisted_AndCapacityNeverExceeded()
    {
        var learners = new[] { "learner-ava", "learner-ben", "learner-cara", "learner-dev" };
        foreach (var l in learners) Enroll(l);
        foreach (var l in learners) { _svc.Drop(Off, l); Enroll(l); AssertInvariants(); }

        void AssertInvariants()
        {
            var s = State();
            Assert.True(s.EnrolledLearnerIds.Count <= s.Capacity);
            Assert.Empty(s.EnrolledLearnerIds.Intersect(s.Waitlist.Select(w => w.LearnerId)));
            Assert.Equal(s.EnrolledLearnerIds.Count, s.EnrolledLearnerIds.Distinct().Count());
        }
    }

    // ---- Read operations ----
    [Fact]
    public void GetState_UnknownOrInvalidOffering_ReturnsNull()
    {
        Assert.Null(_svc.GetState("nope"));
        Assert.Null(_svc.GetState(null));
    }

    [Fact]
    public void GetState_ReturnsSnapshot_NotAffectedByLaterChanges()
    {
        var before = State();
        Enroll("learner-ava");
        Assert.Empty(before.EnrolledLearnerIds);
    }

    // ---- Concurrency ----
    [Fact]
    public async Task ConcurrentEnrolls_NeverExceedCapacity_NoDuplicates_UniqueSequences()
    {
        for (int i = 0; i < 40; i++) _repo.AddLearner(new Api.Models.Learner($"c-{i}", $"Concurrent {i}", ["CS101"]));

        // 40 distinct learners, each submitted 3 times in parallel, capacity 2.
        var tasks = Enumerable.Range(0, 120).Select(i => Task.Run(() => _svc.Enroll(Off, $"c-{i % 40}")));
        var results = await Task.WhenAll(tasks);

        var s = State();
        Assert.Equal(2, s.EnrolledLearnerIds.Count);
        Assert.Equal(38, s.Waitlist.Count);
        var all = s.EnrolledLearnerIds.Concat(s.Waitlist.Select(w => w.LearnerId)).ToList();
        Assert.Equal(40, all.Distinct().Count());
        Assert.Equal(s.Waitlist.Count, s.Waitlist.Select(w => w.Sequence).Distinct().Count());
        Assert.Equal(40, results.Count(r => r.IsSuccess));       // exactly one success per learner
        Assert.Equal(80, results.Count(r => r.Outcome is EnrollOutcome.AlreadyEnrolled or EnrollOutcome.AlreadyWaitlisted));
    }

    [Fact]
    public async Task ConcurrentDrops_PromoteExactlyOnePerSeat()
    {
        for (int i = 0; i < 10; i++) _repo.AddLearner(new Api.Models.Learner($"w-{i}", $"Waiting {i}", ["CS101"]));
        Fill();
        for (int i = 0; i < 10; i++) Enroll($"w-{i}");

        // Both enrolled learners drop, each three times, all at once.
        var drops = new[] { "learner-ava", "learner-ben" }.SelectMany(l => Enumerable.Repeat(l, 3));
        var results = await Task.WhenAll(drops.Select(l => Task.Run(() => _svc.Drop(Off, l))));

        Assert.Equal(2, results.Count(r => r.IsSuccess));
        Assert.Equal(4, results.Count(r => r.Outcome == DropOutcome.NotEnrolled));
        var s = State();
        Assert.Equal(2, s.EnrolledLearnerIds.Count);
        Assert.Equal(["w-0", "w-1"], s.EnrolledLearnerIds.Order());   // earliest two, FIFO
        Assert.Equal(8, s.Waitlist.Count);
    }

    // ---- Singleton wiring ----
    [Fact]
    public void Service_IsSingleton_SharingTheSingletonRepository()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var s1 = factory.Services.CreateScope();
        using var s2 = factory.Services.CreateScope();
        var a = s1.ServiceProvider.GetRequiredService<ICourseEnrollmentService>();
        var b = s2.ServiceProvider.GetRequiredService<ICourseEnrollmentService>();
        Assert.Same(a, b);

        a.Enroll(Off, "learner-ava");
        Assert.True(s2.ServiceProvider.GetRequiredService<ICourseRepository>().IsEnrolled(Off, "learner-ava"));
    }
}
