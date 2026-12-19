using Leitstelle.Core.Database;
using Leitstelle.Core.Routing;
using Leitstelle.Domain.Enums;
using Leitstelle.Domain.Models;
using Leitstelle.Domain.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Leitstelle.Core.Services;

public class SimulationService(
    AppDb db, IRouteService routes, TimeProvider clock, SystemCounter counter, ILogger<SimulationService> logger)
{
    private const double MetersPerSecond = 150;

    public async Task NextSecond()
    {
        var running = await db.Emergencies.Where(e => e.Status == EmergencyStatus.Running).ToListAsync();
        var vehicles = await db.Vehicles.ToListAsync();

        var withoutRoute = vehicles.FirstOrDefault(v => v.NeedsRoute);
        if (withoutRoute != null)
        {
            var road = await routes.GetRoad(withoutRoute.Position, withoutRoute.Destination);
            withoutRoute.StartRoute(RouteSplitter.Split(road, MetersPerSecond));
        }

        var changed = new List<Vehicle>();
        foreach (var vehicle in vehicles)
        {
            var oldStatus = vehicle.Status;
            vehicle.NextSecond();
            if (vehicle.Status != oldStatus) changed.Add(vehicle);

            var emergency = running.FirstOrDefault(e => e.VehicleId == vehicle.Id);
            emergency?.Follow(vehicle, clock.GetUtcNow().UtcDateTime);
        }

        await db.SaveChangesAsync();
        counter.CountSecond();

        foreach (var vehicle in changed)
            logger.LogInformation("{Vehicle} has status {Code} ({Status}).", vehicle.Name, vehicle.StatusCode, vehicle.Status);
    }
}
