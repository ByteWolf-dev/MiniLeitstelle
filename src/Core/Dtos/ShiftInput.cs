using Leitstelle.Domain.Enums;

namespace Leitstelle.Core.Dtos;

public record ShiftInput(
    DateOnly Date, TimeOnly Start, TimeOnly End, ShiftType Type, string? Car,
    string Driver, string? Medic, string? Third, string? Fourth);
