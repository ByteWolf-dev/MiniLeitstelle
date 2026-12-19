using Leitstelle.Domain.Enums;

namespace Leitstelle.Domain.Models;

public class Shift
{
    public int Id { get; private set; }
    public DateOnly Date { get; set; }
    public TimeOnly Start { get; set; }
    public TimeOnly End { get; set; }
    public ShiftType Type { get; set; }
    public string? Car { get; set; }

    public string Driver { get; set; } = "";
    public string? Medic { get; set; }
    public string? Third { get; set; }
    public string? Fourth { get; set; }

    public bool IsNight => End < Start;
}
