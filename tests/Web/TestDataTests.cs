using System.Net.Http.Json;

namespace Leitstelle.Tests.Web;

public class TestDataTests : IDisposable
{
    private readonly TestApp app = new();
    public void Dispose() => app.Dispose();

    [Fact]
    public async Task New_database_has_emergencies_and_a_second_start_adds_no_more()
    {
        for (var start = 1; start <= 2; start++)
        {
            using var client = Start();

            var totals = await client.GetFromJsonAsync<TotalsRow>("/api/statistics");
            Assert.Equal(new TotalsRow(64, 4, 0, 50, 10), totals);

            var history = await client.GetFromJsonAsync<List<EmergencyRow>>("/api/emergencies/history");
            Assert.All(history!.Where(e => e.Status == "Done"), e => Assert.InRange(e.ResponseSeconds!.Value, 10, 60));

            var vehicles = await client.GetFromJsonAsync<List<VehicleRow>>("/api/vehicles");
            Assert.Equal(["RTW 1", "RTW 2", "RTW 3", "RTW 4", "RTW 5"], vehicles!.Select(v => v.Name));
            Assert.All(vehicles!, v => Assert.Equal((2, v.Station), (v.StatusCode, v.Position)));
        }
    }

    [Fact]
    public async Task Old_waiting_emergencies_are_replaced_by_new_ones()
    {
        using (Start()) { }
        app.Clock.NextDay();
        using var client = Start();

        var totals = await client.GetFromJsonAsync<TotalsRow>("/api/statistics");
        Assert.Equal(new TotalsRow(68, 4, 0, 50, 14), totals);
    }

    [Theory]
    [InlineData(-7)]
    [InlineData(0)]
    [InlineData(21)]
    public async Task Roster_is_filled_and_nobody_works_twice_a_day(int days)
    {
        using (Start()) { }
        using var client = Start();
        var date = app.Clock.GetLocalNow().AddDays(days).ToString("yyyy-MM-dd");

        var shifts = await client.GetFromJsonAsync<List<ShiftRow>>($"/api/shifts?date={date}");

        Assert.Equal(10, shifts!.Count);
        var people = shifts.SelectMany(s => new[] { s.Driver, s.Medic, s.Third }).Where(p => p != null).ToList();
        Assert.Equal(people.Count, people.Distinct().Count());
    }

    private HttpClient Start()
    {
        var client = app.WithWebHostBuilder(builder => builder.UseSetting("TestData", "on")).CreateClient();
        client.DefaultRequestHeaders.Authorization = TestApp.Login("tester:test:pass");
        return client;
    }

    private record ShiftRow(string Driver, string? Medic, string? Third);
    private record TotalsRow(int Total, int Waiting, int Running, int Done, int Cancelled);
}
