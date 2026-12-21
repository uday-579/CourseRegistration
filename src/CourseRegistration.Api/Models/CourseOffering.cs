namespace CourseRegistration.Api.Models;

/// <summary>The single course offering in scope: its seat capacity and prerequisite course ids.</summary>
public sealed class CourseOffering
{
    public CourseOffering(string id, string courseCode, int capacity, IEnumerable<string> requiredPrerequisiteCourseIds)
    {
        Id = Guard.Id(id, nameof(id));
        CourseCode = Guard.Id(courseCode, nameof(courseCode));
        if (capacity <= 0)
            throw new ArgumentOutOfRangeException(nameof(capacity), capacity, "Capacity must be greater than zero.");
        Capacity = capacity;
        RequiredPrerequisiteCourseIds = Guard.IdSet(requiredPrerequisiteCourseIds, nameof(requiredPrerequisiteCourseIds));
    }

    public string Id { get; }
    public string CourseCode { get; }
    public int Capacity { get; }

    /// <summary>A learner must have completed ALL of these. Empty means no prerequisites.</summary>
    public IReadOnlySet<string> RequiredPrerequisiteCourseIds { get; }
}
