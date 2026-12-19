using FluentValidation;
using Leitstelle.Core.Dtos;
using Leitstelle.Core.Services;
using Leitstelle.Domain.Models;
using Microsoft.AspNetCore.Mvc;

namespace Leitstelle.Web.Controllers;

[ApiController]
[Route("api/shifts")]
public class ShiftsController(ShiftService shifts, IValidator<ShiftInput> validator) : ControllerBase
{
    [HttpGet]
    public async Task<List<Shift>> GetDay(DateOnly date)
    {
        return await shifts.GetDay(date);
    }

    [HttpGet("{id}")]
    public async Task<Shift> Get(int id)
    {
        return await shifts.Get(id);
    }

    [HttpPost]
    public async Task<ActionResult<Shift>> Create(ShiftInput input)
    {
        var result = validator.Validate(input);
        if (!result.IsValid) return ValidationProblem(new ValidationProblemDetails(result.ToDictionary()));

        var shift = await shifts.Create(input);
        return CreatedAtAction(nameof(Get), new { id = shift.Id }, shift);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, ShiftInput input)
    {
        var result = validator.Validate(input);
        if (!result.IsValid) return ValidationProblem(new ValidationProblemDetails(result.ToDictionary()));

        await shifts.Update(id, input);
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        await shifts.Delete(id);
        return NoContent();
    }
}
