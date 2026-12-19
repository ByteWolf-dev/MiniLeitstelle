using System.Net;
using Leitstelle.Core.Database;
using Leitstelle.Tests.Web;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Leitstelle.Tests.Core;

public class SameMomentTests : IDisposable
{
    private readonly TestApp app = new();
    private readonly HttpClient client;

    public SameMomentTests() => client = app.CreateClient();
    public void Dispose() => app.Dispose();

    [Fact]
    public async Task Two_dispatchers_cannot_send_the_same_ambulance()
    {
        await Create(2);
        var (a, b) = (OpenDatabase(), OpenDatabase());

        a.Emergencies.Find(1)!.Send(a.Vehicles.Find(1)!);
        b.Emergencies.Find(2)!.Send(b.Vehicles.Find(1)!);

        await a.SaveChangesAsync();
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => b.SaveChangesAsync());
    }

    [Fact]
    public async Task One_emergency_cannot_get_two_ambulances()
    {
        await Create(1);
        var (a, b) = (OpenDatabase(), OpenDatabase());

        a.Emergencies.Find(1)!.Send(a.Vehicles.Find(1)!);
        b.Emergencies.Find(1)!.Send(b.Vehicles.Find(2)!);

        await a.SaveChangesAsync();
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => b.SaveChangesAsync());
    }

    [Fact]
    public async Task Old_road_is_not_saved_if_the_ambulance_got_a_new_destination()
    {
        await Create(2);
        var dispatcher = OpenDatabase();
        var vehicle = dispatcher.Vehicles.Find(1)!;
        dispatcher.Emergencies.Find(1)!.Send(vehicle);
        await dispatcher.SaveChangesAsync();

        var simulation = OpenDatabase();
        simulation.Vehicles.Find(1)!.StartRoute([new(48.30, 14.28)]);

        dispatcher.Emergencies.Find(1)!.Cancel(vehicle);
        await dispatcher.SaveChangesAsync();
        dispatcher.Emergencies.Find(2)!.Send(vehicle);
        await dispatcher.SaveChangesAsync();

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => simulation.SaveChangesAsync());
    }

    [Fact]
    public async Task Twenty_requests_for_one_ambulance_give_one_success()
    {
        await Create(20);

        var answers = await Task.WhenAll(Enumerable.Range(1, 20)
            .Select(id => client.PostAsync($"/api/emergencies/{id}/send/1", null)));

        Assert.Equal(1, answers.Count(a => a.StatusCode == HttpStatusCode.OK));
        Assert.Equal(19, answers.Count(a => a.StatusCode == HttpStatusCode.Conflict));
    }

    private async Task Create(int count)
    {
        for (var i = 0; i < count; i++)
            (await client.PostAsync("/api/emergencies/random", null)).EnsureSuccessStatusCode();
    }

    private AppDb OpenDatabase() => app.Services.CreateScope().ServiceProvider.GetRequiredService<AppDb>();
}
