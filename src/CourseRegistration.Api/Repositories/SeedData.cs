using CourseRegistration.Api.Models;

namespace CourseRegistration.Api.Repositories;

/// <summary>Minimal, fictional seed so the app is runnable. Not a course catalog.</summary>
public static class SeedData
{
    public const string OfferingId = "offering-cs201";
    public const string PrerequisiteCourseId = "CS101";

    public static InMemoryCourseRepository CreateSeededRepository()
    {
        var repo = new InMemoryCourseRepository();

        // One offering, small capacity, one prerequisite.
        repo.AddOffering(new CourseOffering(OfferingId, "CS201", capacity: 2, [PrerequisiteCourseId]));

        // Eligible: completed CS101.
        foreach (var (id, name) in new[] { ("learner-ava", "Ava Example"), ("learner-ben", "Ben Sample"),
                                           ("learner-cara", "Cara Demo"), ("learner-dev", "Dev Placeholder") })
            repo.AddLearner(new Learner(id, name, [PrerequisiteCourseId]));

        // Not eligible: have not completed CS101.
        repo.AddLearner(new Learner("learner-eli", "Eli Fictional", []));
        repo.AddLearner(new Learner("learner-fay", "Fay Mock", ["ART100"]));

        return repo;
    }
}
