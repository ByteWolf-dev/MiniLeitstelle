namespace Leitstelle.Web.Dtos;

public record NewEmergency(string Description, int Priority, double Lat, double Lng);
