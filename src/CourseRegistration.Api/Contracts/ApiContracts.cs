namespace CourseRegistration.Api.Contracts;

/// <summary>Request body for both enroll and drop. A null/blank id is rejected by the service as InvalidRequest (400).</summary>
public sealed record LearnerRequest(string? LearnerId);

/// <summary>The one error body used for every non-2xx response. <c>Status</c> is the outcome name.</summary>
public sealed record ErrorResponse(string Status, string Message);

public sealed record EnrollResponse(string Status, string Message, string OfferingId, string LearnerId, int? WaitlistPosition);

public sealed record DropResponse(string Status, string Message, string OfferingId, string DroppedLearnerId, string? PromotedLearnerId);

public sealed record EnrollmentsResponse(string OfferingId, int Capacity, int EnrolledCount, IReadOnlyList<string> LearnerIds);

public sealed record WaitlistEntryResponse(int Position, string LearnerId, long Sequence);

public sealed record WaitlistResponse(string OfferingId, IReadOnlyList<WaitlistEntryResponse> Entries);
