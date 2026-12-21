using CourseRegistration.Api.Repositories;

var builder = WebApplication.CreateBuilder(args);

// Singleton: every request must share the one in-memory store (and, later, the one service/lock).
// The concrete type is registered so the seed/test seam is reachable; ICourseRepository maps to the SAME instance.
builder.Services.AddSingleton<InMemoryCourseRepository>(_ => SeedData.CreateSeededRepository());
builder.Services.AddSingleton<ICourseRepository>(sp => sp.GetRequiredService<InMemoryCourseRepository>());

var app = builder.Build();

// Endpoints and RegistrationService are registered here in later steps.

app.Run();

// Exposed so tests can use WebApplicationFactory<Program>.
public partial class Program { }
