using CourseRegistration.Api.Contracts;
using CourseRegistration.Tests.Support;
using static CourseRegistration.Tests.Support.RegistrationHarness;

namespace CourseRegistration.Tests.Scenarios;

// Requirements: REQUIREMENTS.md "Dropping" + AGENTS.md. Item numbers refer to Prompt 7.
public class DropRequirementsTests
{
    // 12
    [Fact]
    public void Enrolled_learner_drops_and_exactly_one_seat_opens()
    {
        var h = new RegistrationHarness(capacity: 3);
        h.FillCourse();

        var r = h.Drop(E(2));

        Assert.Equal(DropOutcome.Dropped, r.Outcome);
        Assert.Equal(E(2), r.DroppedLearnerId);
        Assert.Equal(2, h.Enrolled.Count);                 // capacity 3 - exactly one seat opened
        Assert.DoesNotContain(E(2), h.Enrolled);
        Assert.Equal(EnrollOutcome.Enrolled, h.Enroll(E(4)).Outcome);   // the seat is usable...
        Assert.Equal(EnrollOutcome.Waitlisted, h.Enroll(E(5)).Outcome); // ...and only one was opened
        h.AssertInvariants();
    }

    // 13
    [Fact]
    public void Waitlisted_only_learner_gets_NotEnrolled_and_nothing_changes()
    {
        var h = new RegistrationHarness(capacity: 1);
        h.FillCourse();
        h.Enroll(E(2));

        h.AssertStateUnchanged(() => Assert.Equal(DropOutcome.NotEnrolled, h.Drop(E(2)).Outcome));

        Assert.Equal([E(2)], h.Waitlist);   // still queued
        h.AssertInvariants();
    }

    // 13
    [Fact]
    public void Never_registered_known_learner_gets_NotEnrolled_and_nothing_changes()
    {
        var h = new RegistrationHarness(capacity: 1);
        h.FillCourse();
        h.AssertStateUnchanged(() => Assert.Equal(DropOutcome.NotEnrolled, h.Drop(E(7)).Outcome));
        h.AssertInvariants();
    }

    // 14
    [Fact]
    public void Repeated_drop_returns_NotEnrolled_and_does_not_promote_a_second_learner_or_corrupt_state()
    {
        var h = new RegistrationHarness(capacity: 1);
        h.Enroll(E(1));
        h.Enroll(E(2));
        h.Enroll(E(3));
        Assert.Equal(DropOutcome.Dropped, h.Drop(E(1)).Outcome);   // e2 promoted

        h.AssertStateUnchanged(() =>
        {
            for (int i = 0; i < 3; i++)
            {
                var again = h.Drop(E(1));
                Assert.Equal(DropOutcome.NotEnrolled, again.Outcome);
                Assert.Null(again.PromotedLearnerId);
            }
        });

        Assert.Equal([E(2)], h.Enrolled);
        Assert.Equal([E(3)], h.Waitlist);
        h.AssertInvariants();
    }

    // 15
    [Fact]
    public void Unknown_offering_on_drop_returns_OfferingNotFound()
    {
        var h = new RegistrationHarness(capacity: 1);
        h.FillCourse();
        h.AssertStateUnchanged(() => Assert.Equal(DropOutcome.OfferingNotFound, h.Svc.Drop("no-such-offering", E(1)).Outcome));
        h.AssertInvariants();
    }

    // 15 (invalid ids)
    [Theory]
    [InlineData(null, "e1")]
    [InlineData("", "e1")]
    [InlineData("off-1", null)]
    [InlineData("off-1", "  ")]
    public void Invalid_ids_on_drop_return_InvalidRequest_and_change_nothing(string? offeringId, string? learnerId)
    {
        var h = new RegistrationHarness(capacity: 1);
        h.FillCourse();
        h.AssertStateUnchanged(() => Assert.Equal(DropOutcome.InvalidRequest, h.Svc.Drop(offeringId, learnerId).Outcome));
        h.AssertInvariants();
    }

    // 16
    [Fact]
    public void Drop_with_nobody_waiting_leaves_the_seat_open_and_reports_no_promotion()
    {
        var h = new RegistrationHarness(capacity: 2);
        h.FillCourse();

        var r = h.Drop(E(1));

        Assert.Equal(DropOutcome.Dropped, r.Outcome);
        Assert.Null(r.PromotedLearnerId);
        Assert.Equal([E(2)], h.Enrolled);
        h.AssertInvariants();
    }

    // 16
    [Fact]
    public void Drop_with_only_ineligible_waiters_leaves_the_seat_open()
    {
        var h = new RegistrationHarness(capacity: 1);
        h.Enroll(E(1));
        h.Enroll(E(2));
        h.MakeIneligible(E(2));

        var r = h.Drop(E(1));

        Assert.Null(r.PromotedLearnerId);
        Assert.Empty(h.Enrolled);           // seat stays open: ineligible learners are never promoted
        Assert.Equal([E(2)], h.Waitlist);
        h.AssertInvariants();
    }

    // 25 (failed requests across the whole API surface leave state untouched)
    [Fact]
    public void A_series_of_failed_requests_leaves_state_untouched()
    {
        var h = new RegistrationHarness(capacity: 2);
        h.FillCourse();
        h.Enroll(E(3));
        h.AssertStateUnchanged(() =>
        {
            h.Svc.Enroll(null, E(1));
            h.Svc.Enroll(OfferingId, "  ");
            h.Svc.Enroll("nope", E(1));
            h.Svc.Enroll(OfferingId, "nobody");
            h.Enroll(E(1));          // already enrolled
            h.Enroll(E(3));          // already waitlisted
            h.Enroll(X(1));          // ineligible
            h.Drop(E(3));            // waitlisted only
            h.Drop(E(9));            // never registered
            h.Drop("nobody");        // unknown learner
            h.Svc.Drop("nope", E(1));
            h.Svc.Drop(OfferingId, null);
        });
        h.AssertInvariants();
    }
}
