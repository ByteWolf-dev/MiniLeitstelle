namespace Leitstelle.Core.Dtos;

public record PriorityStatistics(int Priority, int Emergencies, int? AverageResponseSeconds);
