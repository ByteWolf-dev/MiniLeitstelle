using Leitstelle.Core.Database;
using Leitstelle.Core.Dtos;
using Leitstelle.Core.Routing;
using Leitstelle.Domain.Enums;
using Leitstelle.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Leitstelle.Core.Services;

public class DispatchService(AppDb db, IRouteService routes, TimeProvider clock, ILogger<DispatchService> logger)
{
    public async Task<List<Vehicle>> GetVehicles()
    {
        return await db.Vehicles.OrderBy(v => v.Id).ToListAsync();
    }

    public async Task<List<Emergency>> GetActiveEmergencies()
    {
        return await db.Emergencies
            .Where(e => e.Status == EmergencyStatus.Waiting || e.Status == EmergencyStatus.Running)
            .OrderBy(e => e.Priority)
            .ThenBy(e => e.Id)
            .ToListAsync();
    }

    public async Task<Emergency> Create(string description, int priority, Point place)
    {
        var emergency = new Emergency(description, priority, place, clock.GetUtcNow().UtcDateTime);
        db.Emergencies.Add(emergency);
        await db.SaveChangesAsync();
        logger.LogInformation("Emergency {Id} created with priority {Priority}.", emergency.Id, priority);
        return emergency;
    }

    public async Task<Emergency> CreateRandom()
    {
        string[] descriptions = ["Chest pain", "Fall at home", "Car accident", "Burn", "Breathing problems", "Broken arm"];
        var description = descriptions[Random.Shared.Next(descriptions.Length)];
        var priority = Random.Shared.Next(1, 4);
        return await Create(description, priority, City.RandomPlace());
    }

    public async Task<List<Emergency>> GetHistory()
    {
        return await db.Emergencies
            .Where(e => e.Status == EmergencyStatus.Done || e.Status == EmergencyStatus.Cancelled)
            .OrderByDescending(e => e.Id)
            .Take(10)
            .ToListAsync();
    }

    public async Task<List<VehicleDistance>> GetDistances(int emergencyId)
    {
        var emergency = await FindEmergency(emergencyId);
        var free = (await GetVehicles()).Where(v => v.IsFree).ToList();
        if (free.Count == 0) return [];

        var meters = await routes.GetMeters(free.Select(v => v.Position).ToList(), emergency.Place);
        return free
            .Select((vehicle, i) => new VehicleDistance(vehicle.Id, (int)meters[i]))
            .OrderBy(d => d.Meters)
            .ToList();
    }

    public async Task Send(int emergencyId, int vehicleId)
    {
        var emergency = await FindEmergency(emergencyId);
        var vehicle = await db.Vehicles.FindAsync(vehicleId) ?? throw new KeyNotFoundException("Ambulance not found.");

        emergency.Send(vehicle);
        await db.SaveChangesAsync();
        logger.LogInformation("{Vehicle} sent to emergency {Id}.", vehicle.Name, emergencyId);
    }

    public async Task Cancel(int emergencyId)
    {
        var emergency = await FindEmergency(emergencyId);
        var vehicle = await db.Vehicles.FirstOrDefaultAsync(v => v.Id == emergency.VehicleId);

        emergency.Cancel(vehicle);
        await db.SaveChangesAsync();
        logger.LogInformation("Emergency {Id} cancelled.", emergencyId);
    }

    private async Task<Emergency> FindEmergency(int id)
    {
        return await db.Emergencies.FindAsync(id) ?? throw new KeyNotFoundException("Emergency not found.");
    }
}
