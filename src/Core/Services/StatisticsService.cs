using Leitstelle.Core.Database;
using Leitstelle.Core.Dtos;
using Leitstelle.Domain.Enums;
using Leitstelle.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace Leitstelle.Core.Services;

public class StatisticsService(AppDb db)
{
    public async Task<Totals> GetTotals()
    {
        var all = await db.Emergencies.ToListAsync();
        return new Totals(
            all.Count,
            all.Count(e => e.Status == EmergencyStatus.Waiting),
            all.Count(e => e.Status == EmergencyStatus.Running),
            all.Count(e => e.Status == EmergencyStatus.Done),
            all.Count(e => e.Status == EmergencyStatus.Cancelled),
            AverageResponse(all));
    }

    public async Task<List<PriorityStatistics>> GetByPriority()
    {
        var all = await db.Emergencies.ToListAsync();
        var result = new List<PriorityStatistics>();
        for (var priority = 1; priority <= 3; priority++)
        {
            var some = all.Where(e => e.Priority == priority).ToList();
            result.Add(new PriorityStatistics(priority, some.Count, AverageResponse(some)));
        }
        return result;
    }

    public async Task<List<VehicleStatistics>> GetByVehicle()
    {
        var all = await db.Emergencies.ToListAsync();
        var vehicles = await db.Vehicles.OrderBy(v => v.Id).ToListAsync();
        var result = new List<VehicleStatistics>();
        foreach (var vehicle in vehicles)
        {
            var some = all.Where(e => e.VehicleId == vehicle.Id).ToList();
            result.Add(new VehicleStatistics(vehicle.Name, some.Count, AverageResponse(some)));
        }
        return result;
    }

    private static int? AverageResponse(List<Emergency> emergencies)
    {
        var average = emergencies.Average(e => e.ResponseSeconds);
        return average == null ? null : (int)Math.Round(average.Value);
    }
}
