using System.Net.Http.Json;

namespace Leitstelle.Tests.Web;

public class StatisticsApiTests : IDisposable
{
    private readonly TestApp app = new();
    private readonly HttpClient client;

    public StatisticsApiTests() => client = app.CreateClient();
    public void Dispose() => app.Dispose();

    [Fact]
    public async Task Everything_is_zero_at_first()
    {
        var totals = await client.GetFromJsonAsync<TotalsRow>("/api/statistics");
        Assert.Equal(new TotalsRow(0, 0, 0, 0, 0, null), totals);
    }

    [Fact]
    public async Task Counts_emergencies_and_averages_the_response_time()
    {
        await PlayOneDay();

        var totals = await client.GetFromJsonAsync<TotalsRow>("/api/statistics");

        Assert.Equal(new TotalsRow(Total: 4, Waiting: 1, Running: 2, Done: 0, Cancelled: 1, AverageResponseSeconds: 3), totals);
    }

    [Fact]
    public async Task Shows_every_priority_even_without_emergencies()
    {
        await PlayOneDay();

        var rows = await client.GetFromJsonAsync<List<PriorityRow>>("/api/statistics/priorities");

        Assert.Equal([new(1, 2, 3), new(2, 0, null), new(3, 2, null)], rows);
    }

    [Fact]
    public async Task Shows_the_missions_of_every_ambulance()
    {
        await PlayOneDay();

        var rows = await client.GetFromJsonAsync<List<VehicleStatisticsRow>>("/api/statistics/vehicles");

        Assert.Equal(5, rows!.Count);
        Assert.Contains(new VehicleStatisticsRow("RTW 3", 1, 2), rows);
        Assert.Contains(new VehicleStatisticsRow("RTW 2", 1, 4), rows);
        Assert.Contains(new VehicleStatisticsRow("RTW 1", 0, null), rows);
    }

    private async Task PlayOneDay()
    {
        await Create(1, 48.2915, 14.2660);
        await client.PostAsync("/api/emergencies/1/send/3", null);
        await app.Seconds(2);

        await Create(1, 48.2955, 14.2915);
        await client.PostAsync("/api/emergencies/2/send/2", null);
        await app.Seconds(4);

        await Create(3, 48.30, 14.28);
        await client.PostAsync("/api/emergencies/3/cancel", null);
        await Create(3, 48.30, 14.28);
    }

    private async Task Create(int priority, double lat, double lng)
    {
        var answer = await client.PostAsJsonAsync("/api/emergencies", new { description = "test", priority, lat, lng });
        answer.EnsureSuccessStatusCode();
    }

    private record TotalsRow(int Total, int Waiting, int Running, int Done, int Cancelled, int? AverageResponseSeconds);
    private record PriorityRow(int Priority, int Emergencies, int? AverageResponseSeconds);
    private record VehicleStatisticsRow(string Name, int Missions, int? AverageResponseSeconds);
}
