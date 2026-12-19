using Leitstelle.Core.Services;
using Leitstelle.Domain.Models;
using Microsoft.AspNetCore.Mvc;

namespace Leitstelle.Web.Controllers;

[ApiController]
[Route("api/vehicles")]
public class VehiclesController(DispatchService dispatch) : ControllerBase
{
    [HttpGet]
    public async Task<List<Vehicle>> GetAll()
    {
        return await dispatch.GetVehicles();
    }
}
