using CourseRegistration.Api.Contracts;
using CourseRegistration.Tests.Support;
using static CourseRegistration.Tests.Support.RegistrationHarness;

namespace CourseRegistration.Tests.Scenarios;

// Concurrency (AGENTS.md: one service-level lock, singletons). All start gates are deterministic: no Task.Delay.
public class ConcurrencyRequirementsTests
{
    // 27
    [Fact]
    public async Task One_seat_and_many_simultaneous_eligible_enrolls_enroll_exactly_one_and_waitlist_the_rest_once()
    {
        const int contenders = 24;
        var h = new RegistrationHarness(capacity: 1, eligibleLearners: contenders);

        var results = await Simultaneous.Run(
            Enumerable.Range(1, contenders).Select<int, Func<EnrollResult>>(i => () => h.Enroll(E(i))).ToList());

        Assert.Equal(1, results.Count(r => r.Outcome == EnrollOutcome.Enrolled));
        Assert.Equal(contenders - 1, results.Count(r => r.Outcome == EnrollOutcome.Waitlisted));
        Assert.Single(h.Enrolled);
        Assert.Equal(contenders - 1, h.Waitlist.Count);
        Assert.Equal(contenders, h.Enrolled.Concat(h.Waitlist).Distinct().Count());   // everyone exactly once
        Assert.Equal(h.State.Waitlist.Count, h.State.Waitlist.Select(w => w.Sequence).Distinct().Count());
        Assert.Equal(Enumerable.Range(1, contenders - 1).Select(i => (int?)i).Order(),
            results.Where(r => r.Outcome == EnrollOutcome.Waitlisted).Select(r => r.WaitlistPosition).Order()); // positions 1..n-1, none shared
        h.AssertInvariants();
    }

    // 27 (duplicates racing: same learner submitted many times at once)
    [Fact]
    public async Task Simultaneous_duplicate_requests_from_one_learner_create_exactly_one_record()
    {
        var h = new RegistrationHarness(capacity: 1);
        h.FillCourse();                                   // full: duplicates would race for the waitlist

        var results = await Simultaneous.Run(
            Enumerable.Range(0, 16).Select<int, Func<EnrollResult>>(_ => () => h.Enroll(E(5))).ToList());

        Assert.Equal(1, results.Count(r => r.Outcome == EnrollOutcome.Waitlisted));
        Assert.Equal(15, results.Count(r => r.Outcome == EnrollOutcome.AlreadyWaitlisted));
        Assert.Equal([E(5)], h.Waitlist);
        h.AssertInvariants();
    }

    // 27 (the same drop submitted many times at once)
    [Fact]
    public async Task Simultaneous_duplicate_drops_succeed_once_and_promote_exactly_one_learner()
    {
        var h = new RegistrationHarness(capacity: 1);
        h.Enroll(E(1));
        for (int i = 2; i <= 6; i++) h.Enroll(E(i));

        var results = await Simultaneous.Run(
            Enumerable.Range(0, 16).Select<int, Func<DropResult>>(_ => () => h.Drop(E(1))).ToList());

        Assert.Equal(1, results.Count(r => r.Outcome == DropOutcome.Dropped));
        Assert.Equal(15, results.Count(r => r.Outcome == DropOutcome.NotEnrolled));
        Assert.Equal([E(2)], h.Enrolled);
        Assert.Equal(4, h.Waitlist.Count);
        h.AssertInvariants();
    }

    // 28
    [Fact]
    public async Task Parallel_drops_and_enrolls_keep_every_invariant_and_preserve_fifo()
    {
        const int capacity = 3, waiters = 10, newcomers = 6;
        var h = new RegistrationHarness(capacity, eligibleLearners: capacity + waiters + newcomers);
        h.FillCourse();                                                        // e1..e3 enrolled
        for (int i = 4; i < 4 + waiters; i++) h.Enroll(E(i));                  // e4..e13 waiting, in order

        var actions = new List<Func<object>>();
        for (int i = 1; i <= capacity; i++) { var id = E(i); actions.Add(() => h.Drop(id)); }                     // all seats drop...
        for (int i = 14; i < 14 + newcomers; i++) { var id = E(i); actions.Add(() => h.Enroll(id)); }             // ...while newcomers arrive

        await Simultaneous.Run(actions);

        // Regardless of interleaving: 10 waiters are always ahead of every newcomer, so the freed seats go to e4..e6.
        Assert.Equal(new[] { E(4), E(5), E(6) }.Order(), h.Enrolled.Order());
        Assert.Equal(capacity, h.Enrolled.Count);
        Assert.Equal(waiters + newcomers - capacity, h.Waitlist.Count);
        h.AssertInvariants();
    }
}
