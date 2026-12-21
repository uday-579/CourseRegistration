using CourseRegistration.Api.Models;
using CourseRegistration.Api.Repositories;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace CourseRegistration.Tests.Repositories;

public class InMemoryCourseRepositoryTests
{
    private const string Off = SeedData.OfferingId;
    private static readonly DateTime Now = DateTime.UtcNow;

    private static Enrollment Enr(string learnerId) => new(Guid.NewGuid(), Off, learnerId, Now);
    private static WaitlistEntry Wait(string learnerId, long seq) => new(Guid.NewGuid(), Off, learnerId, seq, Now);
    private static InMemoryCourseRepository Repo() => SeedData.CreateSeededRepository();

    // ---- Lookups / seed ----
    [Fact]
    public void Seed_ProvidesOfferingAndEligibleAndIneligibleLearners()
    {
        var r = Repo();
        var offering = r.GetOffering(Off)!;
        Assert.Equal(2, offering.Capacity);
        Assert.Contains(SeedData.PrerequisiteCourseId, r.GetLearner("learner-ava")!.CompletedCourseIds);
        Assert.DoesNotContain(SeedData.PrerequisiteCourseId, r.GetLearner("learner-eli")!.CompletedCourseIds);
    }

    [Fact]
    public void Lookups_UnknownIds_ReturnNull()
    {
        var r = Repo();
        Assert.Null(r.GetOffering("nope"));
        Assert.Null(r.GetLearner("nope"));
    }

    // ---- Duplicate and conflict rules ----
    [Fact]
    public void AddEnrollment_Duplicate_Throws_AndKeepsSingleRecord()
    {
        var r = Repo();
        r.AddEnrollment(Enr("learner-ava"));
        Assert.Throws<InvalidOperationException>(() => r.AddEnrollment(Enr("learner-ava")));
        Assert.Single(r.GetEnrollments(Off));
    }

    [Fact]
    public void AddWaitlistEntry_Duplicate_Throws_AndKeepsSingleRecord()
    {
        var r = Repo();
        r.AddWaitlistEntry(Wait("learner-ben", 1));
        Assert.Throws<InvalidOperationException>(() => r.AddWaitlistEntry(Wait("learner-ben", 2)));
        Assert.Single(r.GetWaitlist(Off));
    }

    [Fact]
    public void Learner_CannotBeBothEnrolledAndWaitlisted()
    {
        var r = Repo();
        r.AddEnrollment(Enr("learner-ava"));
        r.AddWaitlistEntry(Wait("learner-ben", 1));
        Assert.Throws<InvalidOperationException>(() => r.AddWaitlistEntry(Wait("learner-ava", 2)));
        Assert.Throws<InvalidOperationException>(() => r.AddEnrollment(Enr("learner-ben")));
        Assert.Single(r.GetEnrollments(Off));
        Assert.Single(r.GetWaitlist(Off));
    }

    [Fact]
    public void Add_UnknownLearnerOrOffering_Throws()
    {
        var r = Repo();
        Assert.Throws<InvalidOperationException>(() => r.AddEnrollment(Enr("nobody")));
        Assert.Throws<InvalidOperationException>(() => r.AddWaitlistEntry(Wait("nobody", 1)));
        Assert.Throws<InvalidOperationException>(() =>
            r.AddEnrollment(new Enrollment(Guid.NewGuid(), "no-offering", "learner-ava", Now)));
        Assert.Empty(r.GetEnrollments(Off));
        Assert.Empty(r.GetWaitlist(Off));
    }

    [Fact]
    public void AddWaitlistEntry_DuplicateSequence_Throws()
    {
        var r = Repo();
        r.AddWaitlistEntry(Wait("learner-ben", 5));
        Assert.Throws<InvalidOperationException>(() => r.AddWaitlistEntry(Wait("learner-cara", 5)));
        Assert.Single(r.GetWaitlist(Off));
    }

    [Fact]
    public void IsEnrolled_IsWaitlisted_ReflectState()
    {
        var r = Repo();
        r.AddEnrollment(Enr("learner-ava"));
        r.AddWaitlistEntry(Wait("learner-ben", 1));
        Assert.True(r.IsEnrolled(Off, "learner-ava"));
        Assert.False(r.IsWaitlisted(Off, "learner-ava"));
        Assert.True(r.IsWaitlisted(Off, "learner-ben"));
        Assert.False(r.IsEnrolled(Off, "learner-ben"));
        Assert.False(r.IsEnrolled(Off, "learner-cara"));
    }

    // ---- Sequence ordering ----
    [Fact]
    public void GetWaitlist_IsOrderedBySequence_NotInsertionOrder()
    {
        var r = Repo();
        r.AddWaitlistEntry(Wait("learner-cara", 5));
        r.AddWaitlistEntry(Wait("learner-ben", 2));
        r.AddWaitlistEntry(Wait("learner-dev", 9));
        Assert.Equal(["learner-ben", "learner-cara", "learner-dev"],
            r.GetWaitlist(Off).Select(w => w.LearnerId));
    }

    [Fact]
    public void GetWaitlist_RemovingMiddleEntry_KeepsRemainingSequencesUnchanged()
    {
        var r = Repo();
        r.AddWaitlistEntry(Wait("learner-ben", 1));
        r.AddWaitlistEntry(Wait("learner-cara", 2));
        r.AddWaitlistEntry(Wait("learner-dev", 3));
        r.RemoveWaitlistEntry(Off, "learner-cara");
        Assert.Equal([1L, 3L], r.GetWaitlist(Off).Select(w => w.Sequence));
    }

    // ---- Snapshot isolation ----
    [Fact]
    public void Snapshots_AreCopies_MutatingThemDoesNotAffectStore()
    {
        var r = Repo();
        r.AddEnrollment(Enr("learner-ava"));
        r.AddWaitlistEntry(Wait("learner-ben", 1));

        ((IList<Enrollment>)r.GetEnrollments(Off)).Clear();
        ((IList<WaitlistEntry>)r.GetWaitlist(Off)).Clear();

        Assert.Single(r.GetEnrollments(Off));
        Assert.Single(r.GetWaitlist(Off));
    }

    [Fact]
    public void Snapshot_TakenEarlier_DoesNotSeeLaterChanges()
    {
        var r = Repo();
        var before = r.GetEnrollments(Off);
        r.AddEnrollment(Enr("learner-ava"));
        Assert.Empty(before);
    }

    // ---- Repeated / missing removes ----
    [Fact]
    public void RemoveEnrollment_Repeated_ReturnsFalseSecondTime()
    {
        var r = Repo();
        r.AddEnrollment(Enr("learner-ava"));
        Assert.True(r.RemoveEnrollment(Off, "learner-ava"));
        Assert.False(r.RemoveEnrollment(Off, "learner-ava"));
        Assert.Empty(r.GetEnrollments(Off));
    }

    [Fact]
    public void RemoveWaitlistEntry_Repeated_ReturnsFalseSecondTime()
    {
        var r = Repo();
        r.AddWaitlistEntry(Wait("learner-ben", 1));
        Assert.True(r.RemoveWaitlistEntry(Off, "learner-ben"));
        Assert.False(r.RemoveWaitlistEntry(Off, "learner-ben"));
        Assert.Empty(r.GetWaitlist(Off));
    }

    [Fact]
    public void Remove_NeverAddedLearner_ReturnsFalse_NoStateChange()
    {
        var r = Repo();
        r.AddEnrollment(Enr("learner-ava"));
        Assert.False(r.RemoveEnrollment(Off, "learner-cara"));
        Assert.False(r.RemoveWaitlistEntry(Off, "learner-cara"));
        Assert.Single(r.GetEnrollments(Off));
    }

    [Fact]
    public void RemoveEnrollment_DoesNotTouchWaitlistEntry_AndAllowsReenrollmentAfterwards()
    {
        var r = Repo();
        r.AddEnrollment(Enr("learner-ava"));
        r.AddWaitlistEntry(Wait("learner-ben", 1));
        r.RemoveEnrollment(Off, "learner-ava");
        Assert.Single(r.GetWaitlist(Off));
        r.AddEnrollment(Enr("learner-ava")); // a dropped learner may enrol again
        Assert.True(r.IsEnrolled(Off, "learner-ava"));
    }

    // ---- Seeding / test seam ----
    [Fact]
    public void SetCompletedCourses_ReplacesLearnerCompletedCourses()
    {
        var r = Repo();
        r.SetCompletedCourses("learner-eli", [SeedData.PrerequisiteCourseId]);
        var eli = r.GetLearner("learner-eli")!;
        Assert.Contains(SeedData.PrerequisiteCourseId, eli.CompletedCourseIds);
        Assert.Equal("Eli Fictional", eli.Name); // other fields preserved

        r.SetCompletedCourses("learner-eli", []); // eligibility can also be revoked
        Assert.Empty(r.GetLearner("learner-eli")!.CompletedCourseIds);
    }

    [Fact]
    public void SetCompletedCourses_UnknownLearner_Throws() =>
        Assert.Throws<InvalidOperationException>(() => Repo().SetCompletedCourses("ghost", []));

    [Fact]
    public void SetCompletedCourses_InvalidCourseId_Throws_AndLeavesLearnerUnchanged()
    {
        var r = Repo();
        Assert.Throws<ArgumentException>(() => r.SetCompletedCourses("learner-ava", [" "]));
        Assert.Contains(SeedData.PrerequisiteCourseId, r.GetLearner("learner-ava")!.CompletedCourseIds);
    }

    [Fact]
    public void AddLearner_AddsNewLearner_AndRejectsDuplicateId()
    {
        var r = Repo();
        r.AddLearner(new Learner("learner-new", "New Person", []));
        Assert.NotNull(r.GetLearner("learner-new"));
        Assert.Throws<InvalidOperationException>(() => r.AddLearner(new Learner("learner-new", "Other", [])));
    }

    [Fact]
    public void AddOffering_RejectsDuplicateId() =>
        Assert.Throws<InvalidOperationException>(() =>
            Repo().AddOffering(new CourseOffering(Off, "CS201", 1, [])));

    // ---- Singleton registration ----
    [Fact]
    public void Repository_IsSingleton_AcrossScopes_AndInterfaceMapsToSameInstance()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var scope1 = factory.Services.CreateScope();
        using var scope2 = factory.Services.CreateScope();

        var a = scope1.ServiceProvider.GetRequiredService<ICourseRepository>();
        var b = scope2.ServiceProvider.GetRequiredService<ICourseRepository>();
        var concrete = scope1.ServiceProvider.GetRequiredService<InMemoryCourseRepository>();

        Assert.Same(a, b);
        Assert.Same(a, concrete);
    }

    [Fact]
    public void Repository_StateChangeInOneScope_IsVisibleInAnother()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var scope1 = factory.Services.CreateScope();
        using var scope2 = factory.Services.CreateScope();

        scope1.ServiceProvider.GetRequiredService<ICourseRepository>().AddEnrollment(Enr("learner-ava"));

        Assert.True(scope2.ServiceProvider.GetRequiredService<ICourseRepository>().IsEnrolled(Off, "learner-ava"));
    }

    [Fact]
    public void SeparateHosts_GetIndependentSeededStores()
    {
        using var f1 = new WebApplicationFactory<Program>();
        using var f2 = new WebApplicationFactory<Program>();
        f1.Services.GetRequiredService<ICourseRepository>().AddEnrollment(Enr("learner-ava"));
        Assert.Empty(f2.Services.GetRequiredService<ICourseRepository>().GetEnrollments(Off));
    }
}
