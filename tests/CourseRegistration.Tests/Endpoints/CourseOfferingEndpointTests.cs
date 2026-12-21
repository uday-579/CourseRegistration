using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using CourseRegistration.Api.Repositories;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace CourseRegistration.Tests.Endpoints;

// Each test gets its own host (and therefore its own seeded in-memory store).
// Seed: capacity 2; eligible ava, ben, cara, dev; ineligible eli, fay.
public sealed class CourseOfferingEndpointTests : IDisposable
{
    private const string Base = "/api/course-offerings/" + SeedData.OfferingId;
    private readonly WebApplicationFactory<Program> _factory = new();
    private readonly HttpClient _client;

    public CourseOfferingEndpointTests() => _client = _factory.CreateClient();
    public void Dispose() { _client.Dispose(); _factory.Dispose(); }

    private Task<HttpResponseMessage> Enroll(string learner, string offering = SeedData.OfferingId) =>
        _client.PostAsJsonAsync($"/api/course-offerings/{offering}/enrollments", new { learnerId = learner });

    private Task<HttpResponseMessage> Drop(string learner, string offering = SeedData.OfferingId) =>
        _client.PostAsJsonAsync($"/api/course-offerings/{offering}/drops", new { learnerId = learner });

    private static async Task<JsonElement> Json(HttpResponseMessage r) =>
        (await r.Content.ReadFromJsonAsync<JsonElement>());

    private async Task Fill() { await Enroll("learner-ava"); await Enroll("learner-ben"); }

    // ---- Enroll status mapping ----
    [Fact]
    public async Task Enroll_Success_201_WithStatusInBody()
    {
        var r = await Enroll("learner-ava");
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        var j = await Json(r);
        Assert.Equal("Enrolled", j.GetProperty("status").GetString());
        Assert.Equal("learner-ava", j.GetProperty("learnerId").GetString());
        Assert.Equal(JsonValueKind.Null, j.GetProperty("waitlistPosition").ValueKind);
    }

    [Fact]
    public async Task Enroll_WhenFull_202_Waitlisted_WithPosition()
    {
        await Fill();
        var r = await Enroll("learner-cara");
        Assert.Equal(HttpStatusCode.Accepted, r.StatusCode);
        var j = await Json(r);
        Assert.Equal("Waitlisted", j.GetProperty("status").GetString());
        Assert.Equal(1, j.GetProperty("waitlistPosition").GetInt32());
    }

    [Fact]
    public async Task Enroll_Duplicate_409_AlreadyEnrolled()
    {
        await Enroll("learner-ava");
        var r = await Enroll("learner-ava");
        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        Assert.Equal("AlreadyEnrolled", (await Json(r)).GetProperty("status").GetString());
    }

    [Fact]
    public async Task Enroll_DuplicateWaitlist_409_AlreadyWaitlisted()
    {
        await Fill();
        await Enroll("learner-cara");
        var r = await Enroll("learner-cara");
        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        Assert.Equal("AlreadyWaitlisted", (await Json(r)).GetProperty("status").GetString());
    }

    [Fact]
    public async Task Enroll_PrerequisiteNotMet_422()
    {
        var r = await Enroll("learner-eli");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, r.StatusCode);
        Assert.Equal("PrerequisiteNotMet", (await Json(r)).GetProperty("status").GetString());
    }

    [Fact]
    public async Task Enroll_UnknownLearner_404_LearnerNotFound()
    {
        var r = await Enroll("ghost");
        Assert.Equal(HttpStatusCode.NotFound, r.StatusCode);
        Assert.Equal("LearnerNotFound", (await Json(r)).GetProperty("status").GetString());
    }

    [Fact]
    public async Task Enroll_UnknownOffering_404_OfferingNotFound()
    {
        var r = await Enroll("learner-ava", "no-such-offering");
        Assert.Equal(HttpStatusCode.NotFound, r.StatusCode);
        Assert.Equal("OfferingNotFound", (await Json(r)).GetProperty("status").GetString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(" learner-ava")]
    public async Task Enroll_BlankOrMalformedLearnerId_400(string learner)
    {
        var r = await Enroll(learner);
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Equal("InvalidRequest", (await Json(r)).GetProperty("status").GetString());
    }

    [Fact]
    public async Task Enroll_MissingLearnerIdProperty_400()
    {
        var r = await _client.PostAsJsonAsync($"{Base}/enrollments", new { });
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    [Fact]
    public async Task Enroll_MalformedJson_400_WithStandardErrorBody()
    {
        var r = await _client.PostAsync($"{Base}/enrollments", new StringContent("{not json", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        var j = await Json(r);
        Assert.Equal("InvalidRequest", j.GetProperty("status").GetString());
        Assert.True(j.TryGetProperty("message", out _));
    }

    [Fact]
    public async Task Enroll_EmptyBody_400()
    {
        var r = await _client.PostAsync($"{Base}/enrollments", new StringContent("", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    [Fact]
    public async Task Enroll_NonJsonContentType_400()
    {
        var r = await _client.PostAsync($"{Base}/enrollments", new StringContent("learnerId=learner-ava", Encoding.UTF8, "text/plain"));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    // ---- Drop ----
    [Fact]
    public async Task Drop_Success_200_WithPromotedLearner()
    {
        await Fill();
        await Enroll("learner-cara");
        var r = await Drop("learner-ava");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var j = await Json(r);
        Assert.Equal("Dropped", j.GetProperty("status").GetString());
        Assert.Equal("learner-ava", j.GetProperty("droppedLearnerId").GetString());
        Assert.Equal("learner-cara", j.GetProperty("promotedLearnerId").GetString());
    }

    [Fact]
    public async Task Drop_NobodyWaiting_200_PromotedIsNull()
    {
        await Enroll("learner-ava");
        var r = await Drop("learner-ava");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal(JsonValueKind.Null, (await Json(r)).GetProperty("promotedLearnerId").ValueKind);
    }

    [Theory]
    [InlineData("learner-cara")] // waitlisted only
    [InlineData("learner-dev")]  // known, never registered
    public async Task Drop_NotEnrolled_404_NoStateChange(string learner)
    {
        await Fill();
        await Enroll("learner-cara");
        var r = await Drop(learner);
        Assert.Equal(HttpStatusCode.NotFound, r.StatusCode);
        Assert.Equal("NotEnrolled", (await Json(r)).GetProperty("status").GetString());
        Assert.Equal(2, (await Json(await _client.GetAsync($"{Base}/enrollments"))).GetProperty("enrolledCount").GetInt32());
        Assert.Single((await Json(await _client.GetAsync($"{Base}/waitlist"))).GetProperty("entries").EnumerateArray());
    }

    [Fact]
    public async Task Drop_Repeated_SecondIs404_NotEnrolled()
    {
        await Enroll("learner-ava");
        Assert.Equal(HttpStatusCode.OK, (await Drop("learner-ava")).StatusCode);
        var again = await Drop("learner-ava");
        Assert.Equal(HttpStatusCode.NotFound, again.StatusCode);
        Assert.Equal("NotEnrolled", (await Json(again)).GetProperty("status").GetString());
    }

    [Fact]
    public async Task Drop_UnknownLearner_404_LearnerNotFound()
    {
        var r = await Drop("ghost");
        Assert.Equal(HttpStatusCode.NotFound, r.StatusCode);
        Assert.Equal("LearnerNotFound", (await Json(r)).GetProperty("status").GetString());
    }

    [Fact]
    public async Task Drop_UnknownOffering_404_OfferingNotFound()
    {
        var r = await Drop("learner-ava", "no-such-offering");
        Assert.Equal(HttpStatusCode.NotFound, r.StatusCode);
        Assert.Equal("OfferingNotFound", (await Json(r)).GetProperty("status").GetString());
    }

    [Fact]
    public async Task Drop_BlankLearnerId_400()
    {
        var r = await Drop(" ");
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Equal("InvalidRequest", (await Json(r)).GetProperty("status").GetString());
    }

    // ---- Reads ----
    [Fact]
    public async Task GetEnrollments_ReturnsCapacityCountAndLearners()
    {
        await Enroll("learner-ava");
        var r = await _client.GetAsync($"{Base}/enrollments");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var j = await Json(r);
        Assert.Equal(2, j.GetProperty("capacity").GetInt32());
        Assert.Equal(1, j.GetProperty("enrolledCount").GetInt32());
        Assert.Equal("learner-ava", j.GetProperty("learnerIds")[0].GetString());
    }

    [Fact]
    public async Task GetWaitlist_ReturnsFifoOrder_WithPositions()
    {
        await Fill();
        await Enroll("learner-cara");
        await Enroll("learner-dev");
        var j = await Json(await _client.GetAsync($"{Base}/waitlist"));
        var entries = j.GetProperty("entries").EnumerateArray().ToList();
        Assert.Equal(["learner-cara", "learner-dev"], entries.Select(e => e.GetProperty("learnerId").GetString()));
        Assert.Equal([1, 2], entries.Select(e => e.GetProperty("position").GetInt32()));
        Assert.True(entries[0].GetProperty("sequence").GetInt64() < entries[1].GetProperty("sequence").GetInt64());
    }

    [Theory]
    [InlineData("enrollments")]
    [InlineData("waitlist")]
    public async Task Get_UnknownOffering_404(string resource)
    {
        var r = await _client.GetAsync($"/api/course-offerings/nope/{resource}");
        Assert.Equal(HttpStatusCode.NotFound, r.StatusCode);
        Assert.Equal("OfferingNotFound", (await Json(r)).GetProperty("status").GetString());
    }

    // ---- End-to-end flow and wiring ----
    [Fact]
    public async Task EndToEnd_DropPromotesFifo_ThroughHttp()
    {
        await Fill();
        await Enroll("learner-cara");
        await Enroll("learner-dev");
        await Drop("learner-ava");

        var enrolled = (await Json(await _client.GetAsync($"{Base}/enrollments"))).GetProperty("learnerIds")
            .EnumerateArray().Select(e => e.GetString()).Order().ToList();
        Assert.Equal(["learner-ben", "learner-cara"], enrolled);
        var wl = (await Json(await _client.GetAsync($"{Base}/waitlist"))).GetProperty("entries");
        Assert.Equal("learner-dev", wl[0].GetProperty("learnerId").GetString());
    }

    [Fact]
    public async Task ConcurrentHttpEnrolls_NeverExceedCapacity()
    {
        var repo = _factory.Services.GetRequiredService<InMemoryCourseRepository>();
        for (int i = 0; i < 20; i++) repo.AddLearner(new Api.Models.Learner($"h-{i}", $"Http {i}", ["CS101"]));

        await Task.WhenAll(Enumerable.Range(0, 40).Select(i => Enroll($"h-{i % 20}")));

        var j = await Json(await _client.GetAsync($"{Base}/enrollments"));
        Assert.Equal(2, j.GetProperty("enrolledCount").GetInt32());
        Assert.Equal(18, (await Json(await _client.GetAsync($"{Base}/waitlist"))).GetProperty("entries").GetArrayLength());
    }

    [Fact]
    public async Task OpenApiDocument_IsServedInDevelopment()
    {
        using var dev = _factory.WithWebHostBuilder(b => b.UseEnvironment("Development"));
        var r = await dev.CreateClient().GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Contains("/api/course-offerings/{offeringId}/enrollments", await r.Content.ReadAsStringAsync());
    }
}
