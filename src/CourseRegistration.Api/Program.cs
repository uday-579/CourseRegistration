using CourseRegistration.Api.Endpoints;
using CourseRegistration.Api.Repositories;
using CourseRegistration.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Singleton: every request must share the one in-memory store (and, later, the one service/lock).
// The concrete type is registered so the seed/test seam is reachable; ICourseRepository maps to the SAME instance.
builder.Services.AddSingleton<InMemoryCourseRepository>(_ => SeedData.CreateSeededRepository());
builder.Services.AddSingleton<ICourseRepository>(sp => sp.GetRequiredService<InMemoryCourseRepository>());

// The service owns the single lock, so it MUST be a singleton (a per-request lock would not serialize requests).
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ICourseEnrollmentService, CourseEnrollmentService>();

builder.Services.AddOpenApi(); // minimal OpenAPI document only

var app = builder.Build();

if (app.Environment.IsDevelopment()) app.MapOpenApi(); // served at /openapi/v1.json

app.MapCourseOfferingEndpoints();

app.Run();

// Exposed so tests can use WebApplicationFactory<Program>.
public partial class Program { }
