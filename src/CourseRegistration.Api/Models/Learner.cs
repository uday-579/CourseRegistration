namespace CourseRegistration.Api.Models;

/// <summary>A learner and the courses they have completed (the input to the prerequisite rule).</summary>
/// <remarks>Immutable. Changing eligibility in tests means replacing the learner via the repository seam.</remarks>
public sealed class Learner
{
    public Learner(string id, string name, IEnumerable<string> completedCourseIds)
    {
        Id = Guard.Id(id, nameof(id));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name is required.", nameof(name));
        Name = name;
        CompletedCourseIds = Guard.IdSet(completedCourseIds, nameof(completedCourseIds));
    }

    public string Id { get; }
    public string Name { get; }
    public IReadOnlySet<string> CompletedCourseIds { get; }
}
