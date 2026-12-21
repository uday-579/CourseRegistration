var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// Endpoints, services and repositories are registered here in later steps.

app.Run();

// Exposed so tests can use WebApplicationFactory<Program>.
public partial class Program { }
