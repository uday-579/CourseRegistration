using CourseRegistration.Api.Contracts;
using CourseRegistration.Tests.Support;
using static CourseRegistration.Tests.Support.RegistrationHarness;

namespace CourseRegistration.Tests.Scenarios;

// Requirements: REQUIREMENTS.md "Waitlist" + AGENTS.md (skip-and-retain, one promotion per seat). Item numbers refer to Prompt 7.
public class FifoPromotionRequirementsTests
{
    // 17
    [Fact]
    public void Earliest_eligible_learner_is_promoted_and_nobody_jumps_ahead_of_them()
    {
        var h = new RegistrationHarness(capacity: 1);
        h.Enroll(E(1));
        h.Enroll(E(2)); h.Enroll(E(3)); h.Enroll(E(4));

        var r = h.Drop(E(1));

        Assert.Equal(E(2), r.PromotedLearnerId);
        Assert.Equal([E(2)], h.Enrolled);
        Assert.Equal([E(3), E(4)], h.Waitlist);
        h.AssertInvariants();
    }

    // 17 (order is by arrival, not by learner id)
    [Fact]
    public void Promotion_follows_arrival_order_not_learner_id_order()
    {
        var h = new RegistrationHarness(capacity: 1);
        h.Enroll(E(1));
        h.Enroll(E(9)); h.Enroll(E(2)); h.Enroll(E(5));

        Assert.Equal(E(9), h.Drop(E(1)).PromotedLearnerId);
        Assert.Equal(E(2), h.Drop(E(9)).PromotedLearnerId);
        Assert.Equal(E(5), h.Drop(E(2)).PromotedLearnerId);
        h.AssertInvariants();
    }

    // 18
    [Fact]
    public void Ineligible_waiter_is_skipped_but_keeps_its_original_position()
    {
        var h = new RegistrationHarness(capacity: 1);
        h.Enroll(E(1));
        h.Enroll(E(2)); h.Enroll(E(3)); h.Enroll(E(4));
        var e2Original = h.State.Waitlist.First(w => w.LearnerId == E(2));
        h.MakeIneligible(E(2));

        h.Drop(E(1));

        Assert.DoesNotContain(E(2), h.Enrolled);                         // never promoted while ineligible
        Assert.Equal([E(2), E(4)], h.Waitlist);                          // still ahead of e4: position retained
        Assert.Equal(e2Original, h.State.Waitlist.First(w => w.LearnerId == E(2)));   // same sequence number
        h.AssertInvariants();
    }

    // 19
    [Fact]
    public void Next_eligible_learner_is_promoted_when_an_earlier_one_is_ineligible()
    {
        var h = new RegistrationHarness(capacity: 1);
        h.Enroll(E(1));
        h.Enroll(E(2)); h.Enroll(E(3)); h.Enroll(E(4));
        h.MakeIneligible(E(2));

        var r = h.Drop(E(1));

        Assert.Equal(E(3), r.PromotedLearnerId);
        Assert.Equal([E(3)], h.Enrolled);
        h.AssertInvariants();
    }

    // 19 (several consecutive ineligible waiters)
    [Fact]
    public void Several_consecutive_ineligible_waiters_are_all_skipped_and_retained()
    {
        var h = new RegistrationHarness(capacity: 1);
        h.Enroll(E(1));
        h.Enroll(E(2)); h.Enroll(E(3)); h.Enroll(E(4));
        h.MakeIneligible(E(2)); h.MakeIneligible(E(3));

        Assert.Equal(E(4), h.Drop(E(1)).PromotedLearnerId);
        Assert.Equal([E(2), E(3)], h.Waitlist);
        h.AssertInvariants();
    }

    // 20
    [Fact]
    public void Previously_ineligible_learner_is_promoted_at_a_later_promotion_after_becoming_eligible()
    {
        var h = new RegistrationHarness(capacity: 1);
        h.Enroll(E(1));
        h.Enroll(E(2)); h.Enroll(E(3));
        h.MakeIneligible(E(2));
        Assert.Equal(E(3), h.Drop(E(1)).PromotedLearnerId);   // first promotion skips e2

        h.MakeEligible(E(2));                                  // e2 becomes eligible via the test seam
        var r = h.Drop(E(3));                                  // a later promotion

        Assert.Equal(E(2), r.PromotedLearnerId);
        Assert.Equal([E(2)], h.Enrolled);
        Assert.Empty(h.Waitlist);
        h.AssertInvariants();
    }

    // 20 (original position beats later arrivals)
    [Fact]
    public void Learner_who_regains_eligibility_is_promoted_ahead_of_learners_who_joined_after_them()
    {
        var h = new RegistrationHarness(capacity: 1);
        h.Enroll(E(1));
        h.Enroll(E(2));
        h.MakeIneligible(E(2));
        h.Drop(E(1));                   // seat open (e2 skipped)
        h.Enroll(E(3));                 // e3 takes the open seat: no eligible waiter exists
        h.Enroll(E(4));                 // e4 queues behind e2
        h.MakeEligible(E(2));

        Assert.Equal(E(2), h.Drop(E(3)).PromotedLearnerId);
        h.AssertInvariants();
    }

    // 21
    [Fact]
    public void Promoted_learner_is_removed_from_the_waitlist_and_is_not_in_both_lists()
    {
        var h = new RegistrationHarness(capacity: 1);
        h.Enroll(E(1));
        h.Enroll(E(2)); h.Enroll(E(3));

        h.Drop(E(1));

        Assert.Contains(E(2), h.Enrolled);
        Assert.DoesNotContain(E(2), h.Waitlist);
        Assert.Empty(h.Enrolled.Intersect(h.Waitlist));
        h.AssertInvariants();
    }

    // 22
    [Fact]
    public void Only_one_learner_is_promoted_per_drop_even_when_many_eligible_learners_wait()
    {
        var h = new RegistrationHarness(capacity: 3);
        h.FillCourse();
        for (int i = 4; i <= 9; i++) h.Enroll(E(i));            // six eligible waiters

        var r = h.Drop(E(1));

        Assert.Equal(E(4), r.PromotedLearnerId);
        Assert.Equal(3, h.Enrolled.Count);                        // exactly the freed seat refilled
        Assert.Equal(5, h.Waitlist.Count);
        h.AssertInvariants();
    }

    // 22 (each drop promotes exactly the next in line)
    [Fact]
    public void Successive_drops_promote_waiters_one_at_a_time_in_fifo_order()
    {
        var h = new RegistrationHarness(capacity: 1);
        h.Enroll(E(1));
        for (int i = 2; i <= 5; i++) h.Enroll(E(i));

        for (int i = 1; i <= 4; i++)
        {
            var r = h.Drop(E(i));
            Assert.Equal(E(i + 1), r.PromotedLearnerId);
            Assert.Equal([E(i + 1)], h.Enrolled);
            h.AssertInvariants();
        }
    }
}
