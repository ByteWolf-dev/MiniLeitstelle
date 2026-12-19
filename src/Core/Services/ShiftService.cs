using Leitstelle.Core.Database;
using Leitstelle.Core.Dtos;
using Leitstelle.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace Leitstelle.Core.Services;

public class ShiftService(AppDb db)
{
    public async Task<List<Shift>> GetDay(DateOnly date)
    {
        return await db.Shifts.Where(s => s.Date == date).OrderBy(s => s.Start).ThenBy(s => s.Id).ToListAsync();
    }

    public async Task<Shift> Get(int id)
    {
        return await db.Shifts.FindAsync(id) ?? throw new KeyNotFoundException("Shift not found.");
    }

    public async Task<Shift> Create(ShiftInput input)
    {
        var shift = new Shift();
        Fill(shift, input);
        db.Shifts.Add(shift);
        await db.SaveChangesAsync();
        return shift;
    }

    public async Task Update(int id, ShiftInput input)
    {
        var shift = await Get(id);
        Fill(shift, input);
        await db.SaveChangesAsync();
    }

    public async Task Delete(int id)
    {
        var shift = await Get(id);
        db.Shifts.Remove(shift);
        await db.SaveChangesAsync();
    }

    private static void Fill(Shift shift, ShiftInput input)
    {
        shift.Date = input.Date;
        shift.Start = input.Start;
        shift.End = input.End;
        shift.Type = input.Type;
        shift.Car = input.Car;
        shift.Driver = input.Driver;
        shift.Medic = input.Medic;
        shift.Third = input.Third;
        shift.Fourth = input.Fourth;
    }
}
