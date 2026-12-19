using FluentValidation;
using Leitstelle.Core.Dtos;
using Leitstelle.Core.Services;
using Leitstelle.Domain.Models;
using Leitstelle.Web.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace Leitstelle.Web.Controllers;

[ApiController]
[Route("api/emergencies")]
public class EmergenciesController(DispatchService dispatch, IValidator<NewEmergency> validator) : ControllerBase
{
    [HttpGet]
    public async Task<List<Emergency>> GetActive()
    {
        return await dispatch.GetActiveEmergencies();
    }

    [HttpPost]
    public async Task<ActionResult<Emergency>> Create(NewEmergency input)
    {
        var result = validator.Validate(input);
        if (!result.IsValid) return ValidationProblem(new ValidationProblemDetails(result.ToDictionary()));

        return await dispatch.Create(input.Description, input.Priority, new Point(input.Lat, input.Lng));
    }

    [HttpPost("random")]
    public async Task<Emergency> CreateRandom()
    {
        return await dispatch.CreateRandom();
    }

    [HttpGet("history")]
    public async Task<List<Emergency>> GetHistory()
    {
        return await dispatch.GetHistory();
    }

    [HttpGet("{id}/distances")]
    public async Task<List<VehicleDistance>> GetDistances(int id)
    {
        return await dispatch.GetDistances(id);
    }

    [HttpPost("{id}/send/{vehicleId}")]
    public async Task Send(int id, int vehicleId)
    {
        await dispatch.Send(id, vehicleId);
    }

    [HttpPost("{id}/cancel")]
    public async Task Cancel(int id)
    {
        await dispatch.Cancel(id);
    }
}
