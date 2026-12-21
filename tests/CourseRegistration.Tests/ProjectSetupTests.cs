using Microsoft.AspNetCore.Mvc.Testing;

namespace CourseRegistration.Tests;

// Structure smoke test only: confirms the API host starts under WebApplicationFactory.
// No domain behaviour is tested yet.
public class ProjectSetupTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public ProjectSetupTests(WebApplicationFactory<Program> factory) => _factory = factory;

    [Fact]
    public async Task Host_Starts_AndUnmappedRouteReturns404()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/does-not-exist");
        Assert.Equal(System.Net.HttpStatusCode.NotFound, response.StatusCode);
    }
}
