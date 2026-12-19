namespace Leitstelle.Core.Dtos;

public record Totals(int Total, int Waiting, int Running, int Done, int Cancelled, int? AverageResponseSeconds);
