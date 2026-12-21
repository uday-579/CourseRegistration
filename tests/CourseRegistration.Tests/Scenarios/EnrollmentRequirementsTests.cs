using CourseRegistration.Api.Contracts;
using CourseRegistration.Api.Models;
using CourseRegistration.Tests.Support;
using static CourseRegistration.Tests.Support.RegistrationHarness;

namespace CourseRegistration.Tests.Scenarios;

// Requirements: REQUIREMENTS.md "Enrollment" + AGENTS.md business assumptions. Item numbers refer to Prompt 7.
public class EnrollmentRequirementsTests
{
    // 1
    [Fact]
    public void Enrolls_when_capacity_is_available_and_prerequisites_are_met()
    {
        var h = new RegistrationHarness(capacity: 3);
        var r = h.Enroll(E(1));
        Assert.Equal(EnrollOutcome.Enrolled, r.Outcome);
        Assert.Equal([E(1)], h.Enrolled);
        Assert.Empty(h.Waitlist);
        h.AssertInvariants();
    }

    // 2, 8
    [Theory]
    [InlineData(false)] // seat free
    [InlineData(true)]  // course full
    public void Ineligible_learner_is_rejected_and_never_enrolled_or_waitlisted(bool courseIsFull)
    {
        var h = new RegistrationHarness(capacity: 1);
        if (courseIsFull) h.FillCourse();

        h.AssertStateUnchanged(() => Assert.Equal(EnrollOutcome.PrerequisiteNotMet, h.Enroll(X(1)).Outcome));
        h.AssertInvariants();
    }

    // 3
    [Fact]
    public void Full_course_places_an_eligible_learner_on_the_waitlist()
    {
        var h = new RegistrationHarness(capacity: 2);
        h.FillCourse();
        var r = h.Enroll(E(3));
        Assert.Equal(EnrollOutcome.Waitlisted, r.Outcome);
        Assert.Equal(1, r.WaitlistPosition);
        Assert.Equal([E(3)], h.Waitlist);
        Assert.Equal(2, h.Enrolled.Count);
        h.AssertInvariants();
    }

    // 4
    [Fact]
    public void Duplicate_enrollment_request_creates_no_second_record()
    {
        var h = new RegistrationHarness(capacity: 3);
        h.Enroll(E(1));
        h.AssertStateUnchanged(() => Assert.Equal(EnrollOutcome.AlreadyEnrolled, h.Enroll(E(1)).Outcome));
        Assert.Single(h.Enrolled);
        h.AssertInvariants();
    }

    // 5
    [Fact]
    public void Duplicate_waitlist_request_creates_no_second_entry_and_keeps_position()
    {
        var h = new RegistrationHarness(capacity: 1);
        h.FillCourse();
        h.Enroll(E(2));
        h.Enroll(E(3));
        var before = h.State.Waitlist.First(w => w.LearnerId == E(2));

        h.AssertStateUnchanged(() => Assert.Equal(EnrollOutcome.AlreadyWaitlisted, h.Enroll(E(2)).Outcome));

        Assert.Equal(before, h.State.Waitlist.First(w => w.LearnerId == E(2)));
        h.AssertInvariants();
    }

    // 6
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(" e1 ")]
    public void Invalid_learner_id_returns_InvalidRequest_and_changes_nothing(string? learnerId)
    {
        var h = new RegistrationHarness(capacity: 2);
        h.AssertStateUnchanged(() => Assert.Equal(EnrollOutcome.InvalidRequest, h.Svc.Enroll(OfferingId, learnerId).Outcome));
        h.AssertInvariants();
    }

    // 6
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Invalid_offering_id_returns_InvalidRequest_and_changes_nothing(string? offeringId)
    {
        var h = new RegistrationHarness(capacity: 2);
        h.AssertStateUnchanged(() => Assert.Equal(EnrollOutcome.InvalidRequest, h.Svc.Enroll(offeringId, E(1)).Outcome));
        h.AssertInvariants();
    }

    // 6
    [Fact]
    public void Unknown_offering_and_unknown_learner_return_distinct_not_found_results()
    {
        var h = new RegistrationHarness(capacity: 2);
        h.AssertStateUnchanged(() =>
        {
            Assert.Equal(EnrollOutcome.OfferingNotFound, h.Svc.Enroll("no-such-offering", E(1)).Outcome);
            Assert.Equal(EnrollOutcome.LearnerNotFound, h.Svc.Enroll(OfferingId, "no-such-learner").Outcome);
        });
        h.AssertInvariants();
    }

    // 7
    [Fact]
    public void Already_enrolled_learner_cannot_also_join_the_waitlist_when_the_course_is_full()
    {
        var h = new RegistrationHarness(capacity: 2);
        h.FillCourse();

        h.AssertStateUnchanged(() => Assert.Equal(EnrollOutcome.AlreadyEnrolled, h.Enroll(E(1)).Outcome));

        Assert.Empty(h.Waitlist);
        h.AssertInvariants();
    }

    // 9
    [Fact]
    public void Capacity_of_one_enrolls_exactly_one_then_waitlists_the_next()
    {
        var h = new RegistrationHarness(capacity: 1);
        Assert.Equal(EnrollOutcome.Enrolled, h.Enroll(E(1)).Outcome);
        Assert.Equal(EnrollOutcome.Waitlisted, h.Enroll(E(2)).Outcome);
        Assert.Equal([E(1)], h.Enrolled);
        Assert.Equal([E(2)], h.Waitlist);
        h.AssertInvariants();
    }

    // 9
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(5)]
    public void Capacity_boundary_last_seat_is_enrolled_and_the_next_learner_is_waitlisted(int capacity)
    {
        var h = new RegistrationHarness(capacity);
        for (int i = 1; i <= capacity; i++) Assert.Equal(EnrollOutcome.Enrolled, h.Enroll(E(i)).Outcome);
        Assert.Equal(capacity, h.Enrolled.Count);

        Assert.Equal(EnrollOutcome.Waitlisted, h.Enroll(E(capacity + 1)).Outcome);

        Assert.Equal(capacity, h.Enrolled.Count);
        Assert.Equal([E(capacity + 1)], h.Waitlist);
        h.AssertInvariants();
    }

    // 9
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void Offering_with_capacity_of_zero_or_less_cannot_be_created(int capacity) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new CourseOffering("off-x", "CS999", capacity, []));

    // 10 (AGENTS.md: a dropped learner re-enrolls as a new request)
    [Fact]
    public void Reenrolling_after_a_drop_gets_a_free_seat_when_nobody_eligible_is_waiting()
    {
        var h = new RegistrationHarness(capacity: 1);
        h.Enroll(E(1));
        h.Drop(E(1));

        Assert.Equal(EnrollOutcome.Enrolled, h.Enroll(E(1)).Outcome);
        Assert.Equal([E(1)], h.Enrolled);
        h.AssertInvariants();
    }

    // 10
    [Fact]
    public void Reenrolling_after_a_drop_joins_the_back_of_the_waitlist_when_the_course_is_full()
    {
        var h = new RegistrationHarness(capacity: 1);
        h.Enroll(E(1));
        h.Enroll(E(2));            // waitlisted
        h.Enroll(E(3));            // waitlisted
        h.Drop(E(1));              // e2 promoted

        var r = h.Enroll(E(1));    // e1 comes back: course full again

        Assert.Equal(EnrollOutcome.Waitlisted, r.Outcome);
        Assert.Equal([E(3), E(1)], h.Waitlist);   // behind e3: new request, back of the queue
        Assert.Equal(2, r.WaitlistPosition);
        h.AssertInvariants();
    }

    // 11
    [Fact]
    public void New_enrollment_does_not_take_an_open_seat_while_an_eligible_waitlisted_learner_exists()
    {
        var h = new RegistrationHarness(capacity: 1);
        h.Enroll(E(1));
        h.Enroll(E(2));                 // waitlisted, ahead of anyone new
        h.MakeIneligible(E(2));         // skipped at the drop below, so the seat stays open
        h.Drop(E(1));
        Assert.Empty(h.Enrolled);       // precondition: seat is open, e2 retained but ineligible
        h.MakeEligible(E(2));           // e2 is now an eligible waiter AHEAD of any newcomer

        var r = h.Enroll(E(3));

        Assert.Equal(EnrollOutcome.Waitlisted, r.Outcome);   // e3 must not jump e2
        Assert.Equal([E(2)], h.Enrolled);                    // e2 got the seat
        Assert.Equal([E(3)], h.Waitlist);
        h.AssertInvariants();
    }

    // 11 (complement: the rule only blocks when an ELIGIBLE waiter exists)
    [Fact]
    public void New_enrollment_may_take_an_open_seat_when_only_ineligible_learners_are_waiting()
    {
        var h = new RegistrationHarness(capacity: 1);
        h.Enroll(E(1));
        h.Enroll(E(2));
        h.MakeIneligible(E(2));
        h.Drop(E(1));                   // e2 skipped, seat open

        Assert.Equal(EnrollOutcome.Enrolled, h.Enroll(E(3)).Outcome);
        Assert.Equal([E(2)], h.Waitlist);   // retained
        h.AssertInvariants();
    }
}
