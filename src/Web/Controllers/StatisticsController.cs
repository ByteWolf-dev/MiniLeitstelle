using Leitstelle.Core.Dtos;
using Leitstelle.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace Leitstelle.Web.Controllers;

[ApiController]
[Route("api/statistics")]
public class StatisticsController(StatisticsService statistics, SystemCounter counter) : ControllerBase
{
    [HttpGet]
    public async Task<Totals> GetTotals()
    {
        return await statistics.GetTotals();
    }

    [HttpGet("priorities")]
    public async Task<List<PriorityStatistics>> GetByPriority()
    {
        return await statistics.GetByPriority();
    }

    [HttpGet("vehicles")]
    public async Task<List<VehicleStatistics>> GetByVehicle()
    {
        return await statistics.GetByVehicle();
    }

    [HttpGet("system")]
    public SystemNumbers GetSystem()
    {
        return counter.GetNumbers();
    }
}
