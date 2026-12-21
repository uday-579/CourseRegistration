using CourseRegistration.Api.Contracts;

namespace CourseRegistration.Api.Services;

public interface ICourseEnrollmentService
{
    EnrollResult Enroll(string? offeringId, string? learnerId);
    DropResult Drop(string? offeringId, string? learnerId);

    /// <returns>A consistent snapshot, or null if the offering does not exist (or the id is invalid).</returns>
    CourseState? GetState(string? offeringId);
}
