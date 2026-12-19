using System.Net.Http.Json;
using System.Net;
using Leitstelle.Domain.Models;

namespace Leitstelle.Tests.Web;

public class EmergenciesApiTests : IDisposable
{
    private readonly TestApp app = new();
    private readonly HttpClient client;

    public EmergenciesApiTests() => client = app.CreateClient();
    public void Dispose() => app.Dispose();

    [Fact]
    public async Task Urgent_comes_first_then_the_older_one()
    {
        await Create("old", 2);
        await Create("new", 2);
        await Create("urgent", 1);

        var list = await client.GetFromJsonAsync<List<EmergencyRow>>("/api/emergencies");

        Assert.Equal(["urgent", "old", "new"], list!.Select(e => e.Description));
        Assert.All(list!, e => Assert.Equal("Waiting", e.Status));
    }

    [Theory]
    [InlineData("", 1, 48.30, 14.28)]
    [InlineData("test", 4, 48.30, 14.28)]
    [InlineData("test", 1, 48.20, 14.28)]
    [InlineData("test", 1, 48.30, 16.37)]
    public async Task Wrong_input_is_refused(string description, int priority, double lat, double lng)
    {
        var answer = await client.PostAsJsonAsync("/api/emergencies", new { description, priority, lat, lng });
        Assert.Equal(HttpStatusCode.BadRequest, answer.StatusCode);
    }

    [Fact]
    public async Task Wrong_input_gets_the_reason_for_every_field_and_is_not_saved()
    {
        var answer = await client.PostAsJsonAsync("/api/emergencies", new { description = "", priority = 9, lat = 48.30, lng = 14.28 });

        var text = await answer.Content.ReadAsStringAsync();
        Assert.Contains("Please describe what happened.", text);
        Assert.Contains("The priority must be 1, 2 or 3.", text);
        Assert.Empty((await client.GetFromJsonAsync<List<EmergencyRow>>("/api/emergencies"))!);
    }

    [Fact]
    public async Task Random_emergencies_are_inside_the_city()
    {
        for (var i = 0; i < 20; i++)
            (await client.PostAsync("/api/emergencies/random", null)).EnsureSuccessStatusCode();

        var list = await client.GetFromJsonAsync<List<EmergencyRow>>("/api/emergencies");
        Assert.Equal(20, list!.Count);
        Assert.All(list, e => Assert.InRange(e.Priority, 1, 3));
        Assert.All(list, e => Assert.InRange(e.Place.Lat, City.South, City.North));
        Assert.All(list, e => Assert.InRange(e.Place.Lng, City.West, City.East));
    }

    [Fact]
    public async Task Distances_show_only_free_ambulances_nearest_first()
    {
        await CreateNearRtw3();
        await Create("other", 1);

        var before = await client.GetFromJsonAsync<List<DistanceRow>>("/api/emergencies/1/distances");
        Assert.Equal(5, before!.Count);
        Assert.Equal(3, before[0].VehicleId);
        Assert.InRange(before[0].Meters, 270, 285);

        await Post("/api/emergencies/2/send/3");
        var after = await client.GetFromJsonAsync<List<DistanceRow>>("/api/emergencies/1/distances");
        Assert.DoesNotContain(after!, d => d.VehicleId == 3);
    }

    [Fact]
    public async Task Ambulance_does_the_whole_mission()
    {
        await CreateNearRtw3();
        await Post("/api/emergencies/1/send/3");
        Assert.Equal(3, (await Rtw3()).StatusCode);

        await app.Seconds(2);
        Assert.Equal(4, (await Rtw3()).StatusCode);

        await Until(8);
        var running = Assert.Single((await client.GetFromJsonAsync<List<EmergencyRow>>("/api/emergencies"))!);
        Assert.Equal("Running", running.Status);

        await Until(1);
        Assert.Empty((await client.GetFromJsonAsync<List<EmergencyRow>>("/api/emergencies"))!);
        var done = Assert.Single((await client.GetFromJsonAsync<List<EmergencyRow>>("/api/emergencies/history"))!);
        Assert.Equal("Done", done.Status);
        Assert.Equal(2, done.ResponseSeconds);

        await Until(2);
        var home = await Rtw3();
        Assert.Equal(home.Station, home.Position);
    }

    [Fact]
    public async Task Asks_the_free_route_service_only_once_per_second()
    {
        await Create("first", 1);
        await Create("second", 1);
        await Post("/api/emergencies/1/send/1");
        await Post("/api/emergencies/2/send/2");

        await app.Seconds(1);
        Assert.Equal(1, app.Routes.RoadQuestions);
        await app.Seconds(1);
        Assert.Equal(2, app.Routes.RoadQuestions);
    }

    [Fact]
    public async Task Busy_ambulance_is_refused_with_a_reason_and_free_again_after_cancelling()
    {
        await Create("first", 1);
        await Create("second", 1);
        await Post("/api/emergencies/1/send/3");

        var busy = await client.PostAsync("/api/emergencies/2/send/3", null);
        Assert.Equal(HttpStatusCode.Conflict, busy.StatusCode);
        Assert.Contains("RTW 3 is busy (status 3).", await busy.Content.ReadAsStringAsync());

        await Post("/api/emergencies/1/cancel");
        await Post("/api/emergencies/2/send/3");
    }

    [Theory]
    [InlineData("/api/emergencies/99/cancel")]
    [InlineData("/api/emergencies/99/send/1")]
    [InlineData("/api/emergencies/1/send/99")]
    public async Task Unknown_numbers_are_not_found(string url)
    {
        await Create("test", 1);
        var answer = await client.PostAsync(url, null);
        Assert.Equal(HttpStatusCode.NotFound, answer.StatusCode);
    }

    private Task CreateNearRtw3() => Create("near RTW 3", 1, 48.2915, 14.2660);

    private async Task Post(string url)
    {
        var answer = await client.PostAsync(url, null);
        answer.EnsureSuccessStatusCode();
    }

    private async Task<VehicleRow> Rtw3()
    {
        return (await client.GetFromJsonAsync<List<VehicleRow>>("/api/vehicles"))!.Single(v => v.Name == "RTW 3");
    }

    private async Task Until(int statusCode)
    {
        for (var i = 0; i < 200 && (await Rtw3()).StatusCode != statusCode; i++) await app.Seconds(1);
        Assert.Equal(statusCode, (await Rtw3()).StatusCode);
    }

    private async Task Create(string description, int priority, double lat = 48.30, double lng = 14.28)
    {
        var answer = await client.PostAsJsonAsync("/api/emergencies", new { description, priority, lat, lng });
        answer.EnsureSuccessStatusCode();
    }
}
