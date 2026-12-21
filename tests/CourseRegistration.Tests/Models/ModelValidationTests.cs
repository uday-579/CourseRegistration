using CourseRegistration.Api.Models;

namespace CourseRegistration.Tests.Models;

public class ModelValidationTests
{
    private static readonly DateTime Now = DateTime.UtcNow;

    // ---- CourseOffering ----
    [Fact]
    public void Offering_Valid_Constructs()
    {
        var o = new CourseOffering("off-1", "CS201", 2, ["CS101"]);
        Assert.Equal(2, o.Capacity);
        Assert.Contains("CS101", o.RequiredPrerequisiteCourseIds);
    }

    [Fact]
    public void Offering_NoPrerequisites_IsAllowed() =>
        Assert.Empty(new CourseOffering("off-1", "CS201", 1, []).RequiredPrerequisiteCourseIds);

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Offering_NonPositiveCapacity_Rejected(int capacity) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new CourseOffering("off-1", "CS201", capacity, []));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData(" CS201")]
    public void Offering_InvalidIds_Rejected(string? bad)
    {
        Assert.Throws<ArgumentException>(() => new CourseOffering(bad!, "CS201", 1, []));
        Assert.Throws<ArgumentException>(() => new CourseOffering("off-1", bad!, 1, []));
    }

    [Fact]
    public void Offering_InvalidPrerequisiteId_Rejected() =>
        Assert.Throws<ArgumentException>(() => new CourseOffering("off-1", "CS201", 1, ["CS101", " "]));

    [Fact]
    public void Offering_NullPrerequisites_Rejected() =>
        Assert.Throws<ArgumentNullException>(() => new CourseOffering("off-1", "CS201", 1, null!));

    [Fact]
    public void Offering_PrerequisitesAreCopied_CallerCannotMutateThem()
    {
        var source = new List<string> { "CS101" };
        var o = new CourseOffering("off-1", "CS201", 1, source);
        source.Add("CS999");
        Assert.Single(o.RequiredPrerequisiteCourseIds);
    }

    // ---- Learner ----
    [Fact]
    public void Learner_Valid_Constructs()
    {
        var l = new Learner("l-1", "Ava Example", ["CS101"]);
        Assert.Contains("CS101", l.CompletedCourseIds);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("l-1 ")]
    public void Learner_InvalidId_Rejected(string? bad) =>
        Assert.Throws<ArgumentException>(() => new Learner(bad!, "Ava", []));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Learner_BlankName_Rejected(string? bad) =>
        Assert.Throws<ArgumentException>(() => new Learner("l-1", bad!, []));

    [Fact]
    public void Learner_InvalidCompletedCourseId_Rejected() =>
        Assert.Throws<ArgumentException>(() => new Learner("l-1", "Ava", [""]));

    [Fact]
    public void Learner_DuplicateCompletedCourses_Collapsed() =>
        Assert.Single(new Learner("l-1", "Ava", ["CS101", "CS101"]).CompletedCourseIds);

    // ---- Enrollment ----
    [Fact]
    public void Enrollment_Valid_Constructs()
    {
        var id = Guid.NewGuid();
        var e = new Enrollment(id, "off-1", "l-1", Now);
        Assert.Equal(id, e.Id);
        Assert.Equal(DateTimeKind.Utc, e.EnrolledAtUtc.Kind);
    }

    [Fact]
    public void Enrollment_EmptyGuid_Rejected() =>
        Assert.Throws<ArgumentException>(() => new Enrollment(Guid.Empty, "off-1", "l-1", Now));

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    public void Enrollment_InvalidIds_Rejected(string? bad)
    {
        Assert.Throws<ArgumentException>(() => new Enrollment(Guid.NewGuid(), bad!, "l-1", Now));
        Assert.Throws<ArgumentException>(() => new Enrollment(Guid.NewGuid(), "off-1", bad!, Now));
    }

    [Theory]
    [InlineData(DateTimeKind.Local)]
    [InlineData(DateTimeKind.Unspecified)]
    public void Enrollment_NonUtcTimestamp_Rejected(DateTimeKind kind) =>
        Assert.Throws<ArgumentException>(() =>
            new Enrollment(Guid.NewGuid(), "off-1", "l-1", DateTime.SpecifyKind(DateTime.Now, kind)));

    // ---- WaitlistEntry ----
    [Fact]
    public void WaitlistEntry_Valid_Constructs()
    {
        var w = new WaitlistEntry(Guid.NewGuid(), "off-1", "l-1", 7, Now);
        Assert.Equal(7, w.Sequence);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void WaitlistEntry_NonPositiveSequence_Rejected(long seq) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new WaitlistEntry(Guid.NewGuid(), "off-1", "l-1", seq, Now));

    [Fact]
    public void WaitlistEntry_EmptyGuid_Rejected() =>
        Assert.Throws<ArgumentException>(() => new WaitlistEntry(Guid.Empty, "off-1", "l-1", 1, Now));

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    public void WaitlistEntry_InvalidIds_Rejected(string? bad)
    {
        Assert.Throws<ArgumentException>(() => new WaitlistEntry(Guid.NewGuid(), bad!, "l-1", 1, Now));
        Assert.Throws<ArgumentException>(() => new WaitlistEntry(Guid.NewGuid(), "off-1", bad!, 1, Now));
    }

    [Fact]
    public void WaitlistEntry_NonUtcTimestamp_Rejected() =>
        Assert.Throws<ArgumentException>(() =>
            new WaitlistEntry(Guid.NewGuid(), "off-1", "l-1", 1, DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Local)));
}
