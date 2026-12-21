using System.Text.Json;
using CourseRegistration.Api.Contracts;
using CourseRegistration.Api.Services;

namespace CourseRegistration.Api.Endpoints;

/// <summary>Thin HTTP layer: parse, call the service, map the outcome to a status code. No business rules here.</summary>
public static class CourseOfferingEndpoints
{
    public static IEndpointRouteBuilder MapCourseOfferingEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/course-offerings/{offeringId}");

        group.MapPost("/enrollments", EnrollAsync)
            .WithName("Enroll")
            .Produces<EnrollResponse>(StatusCodes.Status201Created)
            .Produces<EnrollResponse>(StatusCodes.Status202Accepted)
            .Produces<ErrorResponse>(StatusCodes.Status400BadRequest)
            .Produces<ErrorResponse>(StatusCodes.Status404NotFound)
            .Produces<ErrorResponse>(StatusCodes.Status409Conflict)
            .Produces<ErrorResponse>(StatusCodes.Status422UnprocessableEntity);

        group.MapPost("/drops", DropAsync)
            .WithName("Drop")
            .Produces<DropResponse>(StatusCodes.Status200OK)
            .Produces<ErrorResponse>(StatusCodes.Status400BadRequest)
            .Produces<ErrorResponse>(StatusCodes.Status404NotFound);

        group.MapGet("/enrollments", GetEnrollments)
            .WithName("GetEnrollments")
            .Produces<EnrollmentsResponse>()
            .Produces<ErrorResponse>(StatusCodes.Status404NotFound);

        group.MapGet("/waitlist", GetWaitlist)
            .WithName("GetWaitlist")
            .Produces<WaitlistResponse>()
            .Produces<ErrorResponse>(StatusCodes.Status404NotFound);

        return app;
    }

    private static async Task<IResult> EnrollAsync(string offeringId, HttpRequest http, ICourseEnrollmentService service)
    {
        var (request, error) = await ReadBodyAsync(http);
        if (error is not null) return error;

        var r = service.Enroll(offeringId, request!.LearnerId);
        if (!r.IsSuccess)
            return Error(StatusFor(r.Outcome), r.Outcome.ToString(), r.Message);

        var body = new EnrollResponse(r.Outcome.ToString(), r.Message, offeringId, request.LearnerId!, r.WaitlistPosition);
        return Results.Json(body, statusCode: r.Outcome == EnrollOutcome.Enrolled
            ? StatusCodes.Status201Created
            : StatusCodes.Status202Accepted);
    }

    private static async Task<IResult> DropAsync(string offeringId, HttpRequest http, ICourseEnrollmentService service)
    {
        var (request, error) = await ReadBodyAsync(http);
        if (error is not null) return error;

        var r = service.Drop(offeringId, request!.LearnerId);
        if (!r.IsSuccess)
            return Error(StatusFor(r.Outcome), r.Outcome.ToString(), r.Message);

        return Results.Json(new DropResponse(r.Outcome.ToString(), r.Message, offeringId, r.DroppedLearnerId!, r.PromotedLearnerId));
    }

    private static IResult GetEnrollments(string offeringId, ICourseEnrollmentService service)
    {
        var s = service.GetState(offeringId);
        return s is null
            ? Error(StatusCodes.Status404NotFound, nameof(EnrollOutcome.OfferingNotFound), $"Offering '{offeringId}' does not exist.")
            : Results.Json(new EnrollmentsResponse(s.OfferingId, s.Capacity, s.EnrolledLearnerIds.Count, s.EnrolledLearnerIds));
    }

    private static IResult GetWaitlist(string offeringId, ICourseEnrollmentService service)
    {
        var s = service.GetState(offeringId);
        return s is null
            ? Error(StatusCodes.Status404NotFound, nameof(EnrollOutcome.OfferingNotFound), $"Offering '{offeringId}' does not exist.")
            : Results.Json(new WaitlistResponse(s.OfferingId,
                s.Waitlist.Select((w, i) => new WaitlistEntryResponse(i + 1, w.LearnerId, w.Sequence)).ToList()));
    }

    // Reads the JSON body ourselves so a missing or malformed body gets the same error shape as every other failure.
    private static async Task<(LearnerRequest? Request, IResult? Error)> ReadBodyAsync(HttpRequest http)
    {
        try
        {
            var body = await http.ReadFromJsonAsync<LearnerRequest>();
            return body is null
                ? (null, Error(StatusCodes.Status400BadRequest, nameof(EnrollOutcome.InvalidRequest), "A JSON body with a learnerId is required."))
                : (body, null);
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException)
        {
            return (null, Error(StatusCodes.Status400BadRequest, nameof(EnrollOutcome.InvalidRequest), "Request body must be valid JSON, e.g. {\"learnerId\":\"...\"}."));
        }
    }

    private static IResult Error(int statusCode, string status, string message) =>
        Results.Json(new ErrorResponse(status, message), statusCode: statusCode);

    private static int StatusFor(EnrollOutcome o) => o switch
    {
        EnrollOutcome.InvalidRequest => StatusCodes.Status400BadRequest,
        EnrollOutcome.OfferingNotFound or EnrollOutcome.LearnerNotFound => StatusCodes.Status404NotFound,
        EnrollOutcome.AlreadyEnrolled or EnrollOutcome.AlreadyWaitlisted => StatusCodes.Status409Conflict,
        EnrollOutcome.PrerequisiteNotMet => StatusCodes.Status422UnprocessableEntity,
        _ => StatusCodes.Status500InternalServerError // Enrolled/Waitlisted are handled by the caller
    };

    private static int StatusFor(DropOutcome o) => o switch
    {
        DropOutcome.InvalidRequest => StatusCodes.Status400BadRequest,
        DropOutcome.OfferingNotFound or DropOutcome.LearnerNotFound or DropOutcome.NotEnrolled => StatusCodes.Status404NotFound,
        _ => StatusCodes.Status500InternalServerError
    };
}
